# Migration Guide — Upgrading to `v5.0.0` (`EricksonLopez.SharedKernel.*`)

This guide covers upgrading consumers from NuGet `4.0.0` (and legacy `1.x`–`3.x` releases) to the `5.0.0` candidate release of `EricksonLopez.SharedKernel.*`.

---

## 1. Breaking Changes Summary (`4.0.0` -> `5.0.0`)

| ID | Package(s) | Change | Required Consumer Action |
|---|---|---|---|
| **BC-018** | `EricksonLopez.SharedKernel` | `DomainEvent(EventId, DateTimeOffset)` throws `ArgumentException` when `occurredAt.Offset != TimeSpan.Zero`. | Normalize timestamps with `DateTimeOffset.UtcNow` or `.ToUniversalTime()`. |
| **BC-019** | `EricksonLopez.SharedKernel` | `Entity<string>(string id)` rejects whitespace (`string.IsNullOrWhiteSpace`) and `'\0'` characters with `ArgumentException`. | Validate and trim string identifiers before constructing `Entity<string>`. |
| **BC-020** | `EricksonLopez.SharedKernel.Testing` | `DomainEventCollector.CollectedEvents` returns a detached array snapshot (`_collectedEvents.ToArray()`) instead of a live collection view. | Re-read `collector.CollectedEvents` after `CollectFrom(...)` calls. |
| **BC-021** | `EricksonLopez.SharedKernel` | Removed `protected virtual Type GetEqualityType()` from `Entity<TId>` (`CP0002`); equality enforces exact runtime `GetType() == other.GetType()` ([ADR-015](adr/adr-015-rejection-of-proxy-unboxing.md)). | Remove `override Type GetEqualityType()` from entities; use `EntityEqualityComparer<TId>` from `.EntityFrameworkCore` for Castle proxies. |
| **BC-022** | `EricksonLopez.SharedKernel` | `IHasDomainEvents.RequeueDomainEvents` default interface method throws `NotSupportedException` instead of silently no-oping. | Inherit `AggregateRoot<TId>` or explicitly implement `RequeueDomainEvents(...)` on custom `IHasDomainEvents` types. |
| **BC-023** | `.Dapper`, `.EntityFrameworkCore`, `.Json` | `IStrongId<TSelf, TValue>` type parameter constraint tightened from `notnull` to `struct` (`CP0021`) matching `EricksonLopez.DomainPrimitives.Abstractions 4.0.0`. | Model strongly-typed IDs implementing `IStrongId<TSelf, TValue>` as `readonly record struct` (class-based IDs fail constraint checks). |
| **BC-024** | Ecosystem dependencies | Updated Tier-0 `EricksonLopez.Events.Contracts` minimum pin to `3.0.0` (`EricksonLopez.SharedKernel`) and `EricksonLopez.DomainPrimitives.Abstractions` to `4.0.0` (`.Dapper`, `.EntityFrameworkCore`, `.Json`). | Align solution CPM / NuGet references to `Events.Contracts >= 3.0.0` and `DomainPrimitives.Abstractions >= 4.0.0`. |
| **BC-025** | `EricksonLopez.SharedKernel.OpenTelemetry` | `SharedKernelInstrumentation.Version` constant updated from `"3.0.0"` to `"5.0.0"`. | Recompile any consumers embedding the `const string` value and update telemetry dashboards filtering on instrumentation version if pinned. |
| **BC-026** | All runtime & adapter packages | Consolidated target frameworks exclusively on `.NET 10.0 LTS` (`net10.0`), dropping `net8.0` and `net9.0` (`SourceGenerators` remains `netstandard2.0`). | Upgrade consuming projects to `net10.0` before adopting `5.0.0`. |

---

## 2. Core Contracts in `v5.0.0`

| Concept | Type / Interface | Package | Purpose |
|---|---|---|---|
| `Guid` Strong-ID | `IEntityId`, `IEntityId<TSelf>` | `EricksonLopez.SharedKernel` | `Guid`-backed strongly-typed ID contract |
| Generic Strong-ID | `IStrongId<TSelf, TValue>` | `EricksonLopez.DomainPrimitives.Abstractions` (`4.0.0`) | General strongly-typed ID `struct` contract targeted by `.Dapper`, `.EntityFrameworkCore`, `.Json`, and `DapperRegistrationGenerator` |
| Entity Interfaces | `IEntity`, `IEntity<TId>` | `EricksonLopez.SharedKernel` | Entity marker and `Id` contract (`IEntity` slated for `v6.0.0` evaluation) |
| Domain Entity | `Entity<TId>` | `EricksonLopez.SharedKernel` | Base class with runtime type + ID equality (`BC-019`, `BC-021`) |
| Auditing Base Types | `IAuditableEntity`, `AuditableEntity<TId>`, `AuditableAggregateRoot<TId>` | `EricksonLopez.SharedKernel` | Audit/soft-delete entities (slated for `v6.0.0` extraction; prefer `[Audit]` composition) |
| Domain Event Contract | `IHasDomainEvents` | `EricksonLopez.SharedKernel` | Polymorphic contract exposing `DomainEvents`, `ClearDomainEvents()`, `DrainDomainEvents()`, and `RequeueDomainEvents()` (`BC-022`) |
| Aggregate Root Marker | `IAggregateRoot` | `EricksonLopez.SharedKernel` | Marker interface inheriting `IHasDomainEvents` |
| Aggregate Root Base | `AggregateRoot<TId>` | `EricksonLopez.SharedKernel` | Consistency boundary with lazy event buffer and atomic `DrainDomainEvents()` |
| Domain Event Base | `DomainEvent` | `EricksonLopez.SharedKernel` | Abstract record implementing `IDomainEvent` (`EventId` UUIDv7, strict UTC `OccurredAt` per `BC-018`) |
| Persistence Metadata | `TableAttribute`, `ColumnAttribute`, `AuditAttribute`, `TenantScopedAttribute`, `EntityMetadata`, `PropertyMetadata` | `EricksonLopez.SharedKernel.Persistence` | Zero-reflection compile-time schema descriptors (`ADR-037`) |
| Value Objects | Standard C# `record` / `readonly record struct` or `ValueObject` | Language / `EricksonLopez.DomainPrimitives.Abstractions` (`4.0.0`) | Extracted from `SharedKernel` per [ADR-017](adr/adr-017-extraction-of-valueobject.md) |

---

## 3. Code Migration Examples

### A. Remove `GetEqualityType()` Override (`BC-021`)

```csharp
using EricksonLopez.SharedKernel.EntityFrameworkCore;

// When comparing EF Core dynamic proxy instances:
static bool CompareCustomers(Customer proxyCustomer, Customer concreteCustomer) =>
    EntityEqualityComparer<CustomerId>.Default.Equals(proxyCustomer, concreteCustomer);

// Before (v4.0.0)
public sealed class CustomerLegacy : Entity<CustomerId>
{
    public CustomerLegacy(CustomerId id) : base(id) { }

    protected override Type GetEqualityType() => typeof(CustomerLegacy); // CS0115 in v5.0.0
}

// After (v5.0.0)
public sealed class Customer : Entity<CustomerId>
{
    public Customer(CustomerId id) : base(id) { }
}
```

### B. Convert Class-Based `IStrongId<,>` Implementations to `readonly record struct` (`BC-023`)

```csharp
using System;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

// Required in v5.0.0 (struct constraint in DomainPrimitives.Abstractions 4.0.0):
public readonly record struct OrderId(Guid Value) : IStrongId<OrderId, Guid>
{
    public static string PrimitiveName => nameof(OrderId);
    public bool IsDefault => Value == Guid.Empty;
    public static OrderId Empty => new(Guid.Empty);
    public static OrderId Create() => new(Guid.CreateVersion7());
    public static OrderId Create(Guid value) => new(value);

    public static bool TryCreate(Guid value, out OrderId result, out PrimitiveError validationError)
    {
        if (value == Guid.Empty)
        {
            result = default;
            validationError = PrimitiveError.Empty(PrimitiveName);
            return false;
        }

        result = new(value);
        validationError = default;
        return true;
    }
}
```

### C. Explicit `RequeueDomainEvents` on Custom `IHasDomainEvents` (`BC-022`)

```csharp
// Inherit AggregateRoot<TId> (recommended), or explicitly implement RequeueDomainEvents:
public sealed class CustomEventHolder : IHasDomainEvents
{
    private readonly List<IDomainEvent> _events = [];

    public IReadOnlyList<IDomainEvent> DomainEvents => _events.AsReadOnly();
    public void ClearDomainEvents() => _events.Clear();

    public IReadOnlyList<IDomainEvent> DrainDomainEvents()
    {
        var copy = _events.ToArray();
        _events.Clear();
        return copy;
    }

    public void RequeueDomainEvents(IEnumerable<IDomainEvent> events)
    {
        ArgumentNullException.ThrowIfNull(events);
        _events.InsertRange(0, events);
    }
}
```

### D. `Entity<string>` and UTC `DomainEvent` Invariants (`BC-018`, `BC-019`)

```csharp
// Normalize timestamps to UTC:
var evt = new OrderPlacedEvent(orderId) { OccurredAt = DateTimeOffset.UtcNow };
var entity = new TenantEntity("tenant-acme-corp");

// Ensure string identities are trimmed and non-empty without null characters:
public sealed class TenantEntity(string id) : Entity<string>(id);
```

---

## 4. Preparing for `v6.0.0`

When adopting `v5.0.0` in new Bounded Contexts, prefer patterns aligned with planned `v6.0.0` tightening:
- Prefer `protected Entity(TId id)` over parameterless `Entity()` (`ADR-013`).
- Prefer `[Audit]` / `[Column]` composition (`EricksonLopez.SharedKernel.Persistence`) over `AuditableEntity<TId>` / `AuditableAggregateRoot<TId>` (`ADR-020`, `ADR-023`, `ADR-037`).
- Prefer explicit `System.TimeProvider` injection over `OperationTimeContext` (`ADR-024`).
- Prefer `SaveChangesAsync` over synchronous `SaveChanges` when using `DomainEventsInterceptor` (`ADR-031`, `BC-017`).

See [CHANGELOG.md](../CHANGELOG.md) for the complete version history and `BC-001`–`BC-026` break register.
