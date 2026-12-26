# Ecosystem Reference Architecture — `EricksonLopez.*` (`v5.0.0`)

The `EricksonLopez.*` library suite is a modular, high-performance .NET ecosystem built for Domain-Driven Design (DDD), Clean Architecture, CQRS, and Native AOT compilation.

Instead of a monolithic "god-framework", concerns are partitioned into focused, single-responsibility packages organized by architectural tiers.

---

## Tiered Architectural Topology

```mermaid
flowchart TD
    subgraph T0 ["Tier 0 - Foundation Contracts and Core Primitives"]
        EVT_C["EricksonLopez.Events.Contracts (3.0.0): IDomainEvent, IEvent, EventId"]
        DP_ABS["EricksonLopez.DomainPrimitives.Abstractions (4.0.0): IStrongId&lt;TSelf, TValue&gt;, ValueObject"]
        SK["EricksonLopez.SharedKernel (5.0.0): Entity, AggregateRoot, DomainEvent, IHasDomainEvents, IEntityId"]
        RES["EricksonLopez.Result: Result&lt;T&gt;, Error, ValidationResult"]
    end

    subgraph T05 ["Tier 0.5 - Compile-Time Metadata and Source Generation"]
        PERS["EricksonLopez.SharedKernel.Persistence: [Table], [Column], [Audit], [TenantScoped], EntityMetadata"]
        SG["EricksonLopez.SharedKernel.SourceGenerators: DapperRegistrationGenerator, MetadataSourceGenerator"]
    end

    subgraph T12 ["Tier 1 and 2 - Domain and Application Ecosystem Packages"]
        SPEC["EricksonLopez.Specification: Specification&lt;T&gt;, ISpecification"]
        EVT["EricksonLopez.Events: IIntegrationEvent, EventEnvelope"]
        MED["EricksonLopez.Mediator: ICommand, IQuery, IHandler"]
        PAG["EricksonLopez.Pagination: PagedList&lt;T&gt;, Keyset and Offset Parameters"]
    end

    subgraph T3 ["Tier 3 - SharedKernel Integration Adapters and Test SDK"]
        DAP["EricksonLopez.SharedKernel.Dapper"]
        EFC["EricksonLopez.SharedKernel.EntityFrameworkCore"]
        JSN["EricksonLopez.SharedKernel.Json"]
        OTEL["EricksonLopez.SharedKernel.OpenTelemetry"]
        TST["EricksonLopez.SharedKernel.Testing"]
    end

    SK --> EVT_C
    PERS --> SK
    DAP --> SK
    DAP --> DP_ABS
    EFC --> SK
    EFC --> DP_ABS
    JSN --> SK
    JSN --> DP_ABS
    OTEL --> SK
    TST --> SK
    EVT --> EVT_C
    MED --> RES
```

---

## SharedKernel Solution Package Catalog (`v5.0.0`)

| Package | Stratum | Responsibility | Dependencies | Target Frameworks |
|---|---|---|---|---|
| **`EricksonLopez.SharedKernel`** | **Tier 0** | Core DDD `Entity<TId>`, `AggregateRoot<TId>`, `DomainEvent`, `IHasDomainEvents`, `IEntityId`/`IEntityId<TSelf>`, `IDomainEventDispatcher`, `OperationTimeContext`, and `Auditable*` types (audit/ambient clock slated for `v6.0.0` extraction). | `EricksonLopez.Events.Contracts` (`3.0.0`, zero third-party deps) | `net10.0` |
| **`EricksonLopez.SharedKernel.Persistence`** | **Tier 0.5** | Compile-time persistence attributes (`[Table]`, `[Column]`, `[Audit]`, `[TenantScoped]`) and `EntityMetadata`/`PropertyMetadata` (`ADR-037`). | `EricksonLopez.SharedKernel` | `net10.0` |
| **`EricksonLopez.SharedKernel.SourceGenerators`** | **Tier 0.5** | Roslyn incremental source generators (`DapperRegistrationGenerator`, `MetadataSourceGenerator`). `StrongIdGenerator` was removed in `v4.0.0` (`BC-012`). | `Microsoft.CodeAnalysis.CSharp` (`PrivateAssets=all`) | `netstandard2.0` |
| **`EricksonLopez.SharedKernel.Dapper`** | **Tier 3** | `DapperStrongIdRegistry`, `StrongIdTypeHandler<,>`, `EntityIdTypeHandler<TId>`, `DapperBclTypeHandlerRegistry`, and BCL date/time handlers. | `EricksonLopez.SharedKernel`, `EricksonLopez.DomainPrimitives.Abstractions` (`4.0.0`), `Dapper` | `net10.0` |
| **`EricksonLopez.SharedKernel.EntityFrameworkCore`** | **Tier 3** | `DomainEventsInterceptor`, `DomainEventDispatchTiming`, `StrongIdValueConverter<,>`, `EntityEqualityComparer`, model/DI extensions. | `EricksonLopez.SharedKernel`, `EricksonLopez.DomainPrimitives.Abstractions` (`4.0.0`), `Microsoft.EntityFrameworkCore`, `Microsoft.Extensions.DependencyInjection.Abstractions` | `net10.0` |
| **`EricksonLopez.SharedKernel.Json`** | **Tier 3** | `SharedKernelJsonModifiers` (AOT-safe) and `StrongIdJsonConverter<,>` / `StrongIdJsonConverterFactory` (`[RequiresDynamicCode]` / `[RequiresUnreferencedCode]`). | `EricksonLopez.SharedKernel`, `EricksonLopez.DomainPrimitives.Abstractions` (`4.0.0`) | `net10.0` |
| **`EricksonLopez.SharedKernel.OpenTelemetry`** | **Tier 3** | `OpenTelemetryDomainEventDispatcher`, `SharedKernelInstrumentation`, and `TracerProviderBuilder`/`MeterProviderBuilder` extensions. | `EricksonLopez.SharedKernel`, `OpenTelemetry.Api`, `Microsoft.Extensions.DependencyInjection.Abstractions` | `net10.0` |
| **`EricksonLopez.SharedKernel.Testing`** | **Test SDK** | Framework-agnostic `DomainEventCollector` and `AggregateRootTestExtensions`. | `EricksonLopez.SharedKernel` | `net10.0` |

### ValueObject & Strong-ID Ecosystem Boundaries

- **`ValueObject` Extraction ([ADR-017](adr/adr-017-extraction-of-valueobject.md))**: `ValueObject` is **not** defined in `EricksonLopez.SharedKernel`. It lives in `EricksonLopez.DomainPrimitives.Abstractions` (`4.0.0`), or you can model value objects as pure C# `record` / `readonly record struct` types directly ([ADR-003](adr/adr-003-value-object-boxing.md)).
- **Strong-ID Contracts (`v5.0.0`)**:
  - `EricksonLopez.SharedKernel` defines `IEntityId` and `IEntityId<TSelf>` (`Guid`-only), supported by `EntityIdTypeHandler<TId>` in `.Dapper`.
  - `EricksonLopez.DomainPrimitives.Abstractions` (`4.0.0`) defines `IStrongId<TSelf, TValue>`, targeted by `.Dapper` (`DapperStrongIdRegistry`), `.EntityFrameworkCore` (`StrongIdValueConverter<,>`), `.Json` (`StrongIdJsonConverterFactory`), and `DapperRegistrationGenerator`.
  - Unification of these two Strong-ID contracts is scheduled for `v6.0.0`.

---

## Companion Ecosystem Packages

| Package | Responsibility | Dependencies |
|---|---|---|
| **`EricksonLopez.Events.Contracts`** (`3.0.0`) | Tier-0 event contracts (`IEvent`, `IDomainEvent`, `IIntegrationEvent`, `EventId`, envelopes). | Pure .NET BCL (0 NuGet dependencies) |
| **`EricksonLopez.DomainPrimitives.Abstractions`** (`4.0.0`) | `IStrongId<TSelf, TValue>`, `IGuidStrongId<TSelf>`, `ValueObject`, validation attributes. | Pure .NET BCL (0 NuGet dependencies) |
| **`EricksonLopez.Result`** | Functional error handling (`Result<T>`, `Error`). | Pure .NET BCL |
| **`EricksonLopez.Specification`** | Query specification evaluators. | Domain contracts |
| **`EricksonLopez.Events`** / **`EricksonLopez.Outbox`** / **`EricksonLopez.Messaging`** | Outbox stores, integration envelopes, message transports. | `EricksonLopez.Events.Contracts` |
| **`EricksonLopez.Mediator`** / **`EricksonLopez.Pagination`** | In-process CQRS dispatching and pagination contracts. | `EricksonLopez.Result` / Pure .NET BCL |

---

## Cross-Package Integration Example

### 1. Domain Layer (`Domain.csproj`)

Using `IEntityId<OrderId>` (from `EricksonLopez.SharedKernel` alone) or `IStrongId<OrderId, Guid>` (from `EricksonLopez.DomainPrimitives.Abstractions` when integrating with `.EntityFrameworkCore`, `.Dapper`, or `.Json`):

```csharp
using System;
using System.Diagnostics.CodeAnalysis;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;
using EricksonLopez.SharedKernel;

// Option A: IStrongId<OrderId, Guid> from EricksonLopez.DomainPrimitives.Abstractions (4.0.0)
// Compatible with .Dapper, .EntityFrameworkCore, .Json, and DapperRegistrationGenerator.
public readonly record struct OrderId(Guid Value) : IStrongId<OrderId, Guid>
{
    public static string PrimitiveName => nameof(OrderId);
    public bool IsDefault => Value == Guid.Empty;
    public static OrderId Empty => new(Guid.Empty);
    public static OrderId Create() => new(Guid.CreateVersion7());
    public static OrderId Create(Guid value) => new(value);

    public static bool TryCreate(Guid value, out OrderId result, out PrimitiveError validationError)
    {
        result = new(value);
        validationError = default;
        return true;
    }
}

// Option B: IEntityId<InvoiceId> from EricksonLopez.SharedKernel (Guid-only, zero extra package refs)
public readonly record struct InvoiceId(Guid Value) : IEntityId<InvoiceId>
{
    public static InvoiceId Create(Guid value) => new(value);
    public static InvoiceId Parse(string s, IFormatProvider? provider) => new(Guid.Parse(s, provider));
    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out InvoiceId result)
    {
        if (Guid.TryParse(s, provider, out var guid)) { result = new(guid); return true; }
        result = default;
        return false;
    }
}

// Domain Event base record from SharedKernel (implements EricksonLopez.Events.Contracts.IDomainEvent)
public sealed record OrderPlacedEvent(OrderId OrderId, decimal Amount) : DomainEvent;

// Aggregate Root from SharedKernel
public sealed class Order : AggregateRoot<OrderId>
{
    public decimal TotalAmount { get; private set; }

    public Order(OrderId id, decimal amount) : base(id)
    {
        if (amount <= 0)
            throw new ArgumentException("Amount must be positive.", nameof(amount));

        TotalAmount = amount;
    }

    public static Order Place(OrderId id, decimal amount)
    {
        var order = new Order(id, amount);
        order.RaiseDomainEvent(new OrderPlacedEvent(id, amount));
        return order;
    }
}
```

### 2. Infrastructure Layer (`Infrastructure.csproj`)

```csharp
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using EricksonLopez.SharedKernel;

public sealed class UnitOfWorkOutboxRelay
{
    private readonly IDomainEventDispatcher _dispatcher;

    public UnitOfWorkOutboxRelay(IDomainEventDispatcher dispatcher) => _dispatcher = dispatcher;

    public async Task DispatchPendingAsync(IEnumerable<IHasDomainEvents> aggregates, CancellationToken ct)
    {
        foreach (var aggregate in aggregates)
        {
            // Inspect non-destructively via aggregate.DomainEvents if needed, or atomically
            // snapshot and clear via DrainDomainEvents() (ClearDomainEvents() clears without returning;
            // RequeueDomainEvents() restores drained events on rollback).
            var events = aggregate.DrainDomainEvents();
            if (events.Count > 0)
            {
                await _dispatcher.DispatchAsync(events, ct);
            }
        }
    }
}
```

---

## Architectural Governance Rules

1. **Tier-0 Purity:** `EricksonLopez.SharedKernel` references zero third-party runtime packages — only the .NET BCL and Tier-0 `EricksonLopez.Events.Contracts` (`3.0.0`, [ADR-035](adr/adr-035-events-contracts-tier-0-foundation-boundary.md)).
2. **Native AOT & Trimming Discipline:** All runtime `src/` assemblies compile with `IsAotCompatible=true` and `IsTrimmable=true` (and `TreatWarningsAsErrors=true`). Reflection-based convenience APIs (`RegisterFromAssembly*`, `RegisterByConvention`, `ConfigureStrongIdsFromAssembly*`, `StrongIdJsonConverter*`) are explicitly gated with `[RequiresDynamicCode]` / `[RequiresUnreferencedCode]`.
3. **No Lateral Adapter Coupling:** `.Dapper`, `.EntityFrameworkCore`, `.Json`, and `.OpenTelemetry` depend inward on `EricksonLopez.SharedKernel` and never on one another.
