# Quick Start — EricksonLopez.SharedKernel (`v5.0.0`)

Get a working Domain-Driven Design (DDD) aggregate root, strongly-typed identifier, and atomic domain event drain running on `.NET 10 LTS` (`net10.0`) in under five minutes.

---

## Prerequisites

- [.NET 10.0 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (`10.0.100` or compatible per [`global.json`](../global.json))
- `<TargetFramework>net10.0</TargetFramework>`, `<Nullable>enable</Nullable>`, and explicit `using` directives (`<ImplicitUsings>disable</ImplicitUsings>`)

---

## 1. Install the Core Package

```bash
dotnet add package EricksonLopez.SharedKernel
```

If you also use `IStrongId<TSelf, TValue>` with `.EntityFrameworkCore`, `.Dapper`, or `.Json`, add `EricksonLopez.DomainPrimitives.Abstractions` (`4.0.0`) alongside the desired adapter package (or implement `IEntityId<TSelf>` from `EricksonLopez.SharedKernel` alone for zero-dependency `Guid` identities).

---

## 2. Define a Strongly-Typed Identifier, Domain Event, and Aggregate Root

Aligned with [`Level01_QuickStart.cs`](../samples/EricksonLopez.SharedKernel.Showcase/Levels/Level01_QuickStart.cs) and [Showcase Level 01](showcase/level-01-quick-start.md):

```csharp
using System;
using System.Collections.Generic;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;
using EricksonLopez.Events.Contracts;
using EricksonLopez.SharedKernel;

public readonly record struct CustomerId(Guid Value) : IStrongId<CustomerId, Guid>
{
    public static string PrimitiveName => nameof(CustomerId);
    public bool IsDefault => Value == Guid.Empty;
    public static CustomerId Empty => new(Guid.Empty);
    public static CustomerId Create() => new(Guid.CreateVersion7());
    public static CustomerId Create(Guid value) => new(value);

    public static bool TryCreate(Guid value, out CustomerId result, out PrimitiveError validationError)
    {
        result = new(value);
        validationError = default;
        return true;
    }
}

public sealed record CustomerRegisteredEvent(CustomerId CustomerId, string Name, string Email) : DomainEvent;

public sealed class Customer : AggregateRoot<CustomerId>
{
    public string Name { get; private set; }
    public string Email { get; private set; }

    private Customer(CustomerId id, string name, string email) : base(id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        Name = name;
        Email = email;
    }

    public static Customer Register(CustomerId id, string name, string email)
    {
        var customer = new Customer(id, name, email);
        customer.RaiseDomainEvent(new CustomerRegisteredEvent(id, name, email));
        return customer;
    }
}
```

---

## 3. Raise and Atomically Drain Domain Events

```csharp
using System;
using System.Collections.Generic;
using EricksonLopez.Events.Contracts;

var customerId = CustomerId.Create(Guid.CreateVersion7());
var customer = Customer.Register(customerId, "Alice Smith", "alice@example.com");

// Atomically detaches and snapshots pending domain events:
IReadOnlyList<IDomainEvent> initialEvents = customer.DrainDomainEvents();

Console.WriteLine($"Customer: {customer.Id.Value} ({customer.Name})");
Console.WriteLine($"Domain events drained: {initialEvents.Count}");

foreach (IDomainEvent domainEvent in initialEvents)
{
    Console.WriteLine($"  -> {domainEvent.GetType().Name} [EventId: {domainEvent.Id}, OccurredAt: {domainEvent.OccurredAt:O}]");
}

// Subsequent drains return a shared empty list with 0 B heap allocation:
Console.WriteLine($"Remaining events: {customer.DrainDomainEvents().Count}");
```

### Expected Output

```text
Customer: 0195a8f0-4c2b-7d1e-9a10-000000000001 (Alice Smith)
Domain events drained: 1
  -> CustomerRegisteredEvent [EventId: 0195a8f0-4c2b-7d1e-9a10-000000000002, OccurredAt: 2026-12-22T12:00:00.0000000+00:00]
Remaining events: 0
```

---

## 4. Run the Full Executable Showcase

Execute all 12 interactive showcase levels locally:

```bash
dotnet run --project samples/EricksonLopez.SharedKernel.Showcase/EricksonLopez.SharedKernel.Showcase.csproj -c Release -- --all
```

---

## Next Steps

- [Getting Started](getting-started.md) — Step-by-step domain modeling, `IEntityId<TSelf>` vs `IStrongId<TSelf, TValue>`, and rollback restoration (`RequeueDomainEvents`).
- [Architecture & Invariants](architecture.md) — Clean Architecture boundary diagrams, lazy event buffer state machine, and Native AOT compatibility.
- [Performance Guide](performance.md) — Zero-allocation mechanics and BenchmarkDotNet results.
- [API Reference](api-reference.md) — Complete 12-section contract documentation for all 8 packages.
