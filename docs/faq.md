# Frequently Asked Questions (FAQ) — EricksonLopez.SharedKernel (`v5.0.0`)

---

## 1. What types does `EricksonLopez.SharedKernel` provide?

`EricksonLopez.SharedKernel` (`L0-Core`) provides 15 public types:

| Type | Kind | Purpose |
|---|---|---|
| `IEntity` | `interface` | Non-generic entity marker (slated for `v6.0.0` evaluation per ADR-027) |
| `IEntity<TId>` | `interface` | Generic entity contract exposing `Id` |
| `IEntityId` / `IEntityId<TSelf>` | `interface` | `Guid`-backed strongly-typed identifier contracts |
| `Entity<TId>` | `abstract class` | Base entity class with runtime type + ID equality |
| `IHasDomainEvents` | `interface` | Non-generic contract exposing `DomainEvents`, `ClearDomainEvents()`, `DrainDomainEvents()`, `RequeueDomainEvents()` |
| `IAggregateRoot` | `interface` | Marker contract inheriting `IHasDomainEvents` |
| `AggregateRoot<TId>` | `abstract class` | Transactional boundary base class with lazy event buffer and atomic `DrainDomainEvents()` |
| `DomainEvent` | `abstract record` | Time-ordered domain event base record (`EventId` UUIDv7, strict UTC `OccurredAt`) |
| `DomainEventIdentityEqualityComparer` | `sealed class` | `IEqualityComparer` comparing events strictly by `Id` |
| `IDomainEventDispatcher` | `interface` | Dispatcher port (`DispatchAsync` + fail-closed `Dispatch` DIM) |
| `OperationTimeContext` | `static class` | Ambient `AsyncLocal` UTC timestamp scope (slated for `TimeProvider` migration in `v6.0.0`) |
| `IAuditableEntity`, `AuditableEntity<TId>`, `AuditableAggregateRoot<TId>` | `interface` / `abstract class` | Built-in audit/soft-delete types (slated for `v6.0.0` extraction per ADR-020 / ADR-023) |

`IStrongId<TSelf, TValue>`, `ValueObject`, and `ValueObjectAttribute` are defined in `EricksonLopez.DomainPrimitives.Abstractions` (`4.0.0`).

---

## 2. Why are `Result<T>` and `Error` not included in this package?

Per [ADR-014](adr/adr-014-removal-of-result-dependency.md), functional error handling types live in `EricksonLopez.Result` so `EricksonLopez.SharedKernel` keeps zero third-party runtime dependencies.

---

## 3. How does `AggregateRoot<TId>` achieve 0 bytes allocation on hydration?

`AggregateRoot<TId>` keeps its internal `_domainEvents` backing list `null` until `RaiseDomainEvent` is called. When hydrating read-only aggregates, `_domainEvents` remains `null` and `DrainDomainEvents()` returns a shared empty `IReadOnlyList<IDomainEvent>` with zero heap allocations.

---

## 4. Why does `DomainEvent` require UTC timestamps (`Offset == TimeSpan.Zero`)?

Per `BC-018` (`v5.0.0+`), `DomainEvent(EventId, DateTimeOffset)` and `DomainEvent(Guid, DateTimeOffset)` reject non-UTC offsets (`Offset != TimeSpan.Zero`) with `ArgumentException` to eliminate timezone ambiguity in event sourcing and outbox persistence.

---

## 5. How should Unit of Work / Outbox dispatch domain events?

Inspect non-destructively via `DomainEvents` if needed, or atomically detach and snapshot via `DrainDomainEvents()` — and restore on failure with `RequeueDomainEvents(events)`:

```csharp
var events = aggregate.DrainDomainEvents();
await dispatcher.DispatchAsync(events, ct);
```
