# Getting Started — EricksonLopez.SharedKernel (`v5.0.0`)

**EricksonLopez.SharedKernel** provides the foundational DDD Shared Kernel abstractions for .NET 10 architectures.

This guide walks you through building an end-to-end domain model with Entities, Aggregate Roots, Strongly-Typed IDs, Value Objects, and Domain Events.

---

## What You Will Learn

1. The architectural role of Tier-0 foundation libraries
2. How to eliminate Primitive Obsession using `IEntityId<TSelf>` (in `SharedKernel`) or `IStrongId<TSelf, TValue>` (in `DomainPrimitives.Abstractions`)
3. How to model structural domain concepts with C# `record` / `readonly record struct` value objects
4. How to encapsulate state and identity with `Entity<TId>`
5. How to enforce transactional boundaries with `AggregateRoot<TId>`
6. How to raise time-ordered domain events with `DomainEvent`
7. How to implement non-generic polymorphic event draining in Infrastructure using `IHasDomainEvents`

---

## Step 1 — Installation

```bash
dotnet add package EricksonLopez.SharedKernel
```

| Target Framework | Native AOT | Trimming | Dependencies |
|---|---|---|---|
| `net10.0` | ✅ Fully Supported | ✅ `IsTrimmable=true` | `EricksonLopez.Events.Contracts` (`3.0.0`, zero third-party deps) |

---

## Step 2 — Understanding the Mental Model

```
Your Domain Layer
│
├── AggregateRoot<TId>   ← Transactional Consistency Boundary & Lazy Event Buffer
│     ├── Entity<TId>    ← Identity-based Domain Objects (Runtime Type + ID Equality)
│     ├── Value Objects  ← Structural Domain Concepts (C# records with structural equality)
│     └── DomainEvent    ← Sequential UUIDv7 Domain Event Facts (UTC OccurredAt)
│
└── IEntityId<TSelf> / IStrongId<TSelf, TValue> ← Strongly-Typed Entity Identifiers
```

**Golden Rules:**
- Only `AggregateRoot<TId>` can call `RaiseDomainEvent` — child entities delegate event emission to their root.
- Identifiers should be supplied via `base(id)` and cannot be `default(TId)` (or whitespace / `'\0'` for `Entity<string>`).
- Value Objects are immutable C# `record` or `readonly record struct` types with structural equality ([ADR-003](adr/adr-003-value-object-boxing.md), [ADR-017](adr/adr-017-extraction-of-valueobject.md)).
- Domain Events carry time-ordered UUIDv7 `Id` (`EventId`) and strict UTC `OccurredAt` timestamps (`Offset == TimeSpan.Zero`, `BC-018`). Backward-compatibility aliases `EventId` and `OccurredOn` are available.

---

## Step 3 — Strongly-Typed IDs & Value Objects

### Strongly-Typed ID (`IEntityId<TSelf>` in `EricksonLopez.SharedKernel`)

```csharp
using System;
using System.Diagnostics.CodeAnalysis;
using EricksonLopez.SharedKernel;

public readonly record struct OrderId(Guid Value) : IEntityId<OrderId>
{
    public static OrderId Create(Guid value) => new(value);
    public static OrderId New() => new(Guid.CreateVersion7());

    public static OrderId Parse(string s, IFormatProvider? provider)
        => new(Guid.Parse(s, provider));

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out OrderId result)
    {
        if (Guid.TryParse(s, provider, out var guid))
        {
            result = new(guid);
            return true;
        }
        result = default;
        return false;
    }
}

public readonly record struct CustomerId(Guid Value) : IEntityId<CustomerId>
{
    public static CustomerId Create(Guid value) => new(value);
    public static CustomerId New() => new(Guid.CreateVersion7());

    public static CustomerId Parse(string s, IFormatProvider? provider)
        => new(Guid.Parse(s, provider));

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out CustomerId result)
    {
        if (Guid.TryParse(s, provider, out var guid))
        {
            result = new(guid);
            return true;
        }
        result = default;
        return false;
    }
}
```

*(When integrating with `EricksonLopez.SharedKernel.EntityFrameworkCore`, `EricksonLopez.SharedKernel.Dapper` (`DapperStrongIdRegistry`), or `EricksonLopez.SharedKernel.Json`, implement `IStrongId<TSelf, TValue>` from `EricksonLopez.DomainPrimitives.Abstractions 4.0.0`.)*

### Value Objects

```csharp
public sealed record Address(string Street, string City, string PostalCode);

public readonly record struct Money(decimal Amount, string Currency);
```

---

## Step 4 — Domain Entities & Aggregate Roots

### Child Entity

```csharp
using System;
using EricksonLopez.SharedKernel;

public sealed class OrderLine : Entity<Guid>
{
    public string ProductName { get; }
    public Money UnitPrice { get; }
    public int Quantity { get; }

    public OrderLine(Guid id, string productName, Money unitPrice, int quantity) : base(id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(productName);
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity));

        ProductName = productName;
        UnitPrice = unitPrice;
        Quantity = quantity;
    }

    public decimal LineTotal => UnitPrice.Amount * Quantity;
}
```

### Domain Event & Aggregate Root

```csharp
using System;
using System.Collections.Generic;
using EricksonLopez.SharedKernel;

public sealed record OrderPlacedEvent(OrderId OrderId, CustomerId CustomerId, decimal Total) : DomainEvent;

public sealed class Order : AggregateRoot<OrderId>
{
    private readonly List<OrderLine> _lines = [];

    public CustomerId CustomerId { get; }
    public IReadOnlyCollection<OrderLine> Lines => _lines.AsReadOnly();

    private Order(OrderId id, CustomerId customerId) : base(id)
    {
        CustomerId = customerId;
    }

    public static Order Place(OrderId id, CustomerId customerId)
    {
        var order = new Order(id, customerId);
        order.RaiseDomainEvent(new OrderPlacedEvent(id, customerId, 0m));
        return order;
    }

    public void AddLine(string productName, Money unitPrice, int quantity)
    {
        var line = new OrderLine(Guid.CreateVersion7(), productName, unitPrice, quantity);
        _lines.Add(line);
    }
}
```

---

## Step 5 — Infrastructure Integration (Unit of Work / Outbox)

The library provides non-generic `IHasDomainEvents` and `IAggregateRoot` contracts to decouple infrastructure from concrete generic entity types:

```csharp
using System.Threading;
using System.Threading.Tasks;
using EricksonLopez.SharedKernel;

public static class EventDispatchHelper
{
    public static async Task DrainAndDispatchAsync(
        IHasDomainEvents aggregate,
        IDomainEventDispatcher dispatcher,
        CancellationToken ct)
    {
        // DrainDomainEvents() atomically detaches and snapshots pending events.
        // Inspect non-destructively via aggregate.DomainEvents, discard via ClearDomainEvents(),
        // or restore on rollback via RequeueDomainEvents(events).
        var events = aggregate.DrainDomainEvents();
        if (events.Count == 0)
            return;

        try
        {
            await dispatcher.DispatchAsync(events, ct);
        }
        catch
        {
            aggregate.RequeueDomainEvents(events);
            throw;
        }
    }
}
```

---

## Next Steps

| Resource | Description |
|---|---|
| [Cookbook](cookbook.md) | Practical DDD recipes for real-world scenarios |
| [Public API Surface](public-api.md) | Exhaustive 8-package contract reference (`v5.0.0`) |
| [API Reference](api-reference.md) | Core `EricksonLopez.SharedKernel` technical reference |
| [Best Practices](best-practices.md) | Recommended patterns and architectural guidelines |
| [Anti-Patterns](anti-patterns.md) | Common DDD mistakes and architectural anti-patterns |
| [Architecture Guide](architecture.md) | Detailed topology, diagrams, and component lifecycles |
| [Performance Guide](performance.md) | Allocation benchmarks and optimization profiles |
| [Showcase](../samples/EricksonLopez.SharedKernel.Showcase/Program.cs) | Runnable Native AOT showcase implementation |
