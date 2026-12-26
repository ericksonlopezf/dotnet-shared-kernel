# Level 00 — Conceptual Overview & Architectural Principles (`v5.0.0`)

> **Executable Source:** [`samples/EricksonLopez.SharedKernel.Showcase/Levels/Level00_Conceptual.cs`](../../samples/EricksonLopez.SharedKernel.Showcase/Levels/Level00_Conceptual.cs)

---

## What Problem Does `EricksonLopez.SharedKernel` Solve?

`EricksonLopez.SharedKernel` is the Tier-0 DDD and Clean Architecture substrate for `.NET 10 LTS` (`net10.0`, with `netstandard2.0` for Roslyn source generators). It resolves five recurring enterprise failure modes:

1. **Primitive Obsession**: Eliminates raw `Guid`, `int`, `long`, and `string` keys via `IEntityId<TSelf>` and `IStrongId<TSelf, TValue>`.
2. **Identity & Boundary Confusion**: Separates `Entity<TId>` (runtime type + non-default ID equality) from `AggregateRoot<TId>` (transactional consistency boundary).
3. **Leaky Event Lifecycles**: Restricts `RaiseDomainEvent` to `AggregateRoot<TId>` and transfers ownership atomically via `IHasDomainEvents.DrainDomainEvents()`.
4. **Hydration Overhead**: Guarantees `0 B` event buffer allocation when hydrating read-only aggregates.
5. **Native AOT Violations**: Enforces `IsAotCompatible=true`, `IsTrimmable=true`, and compile-time Roslyn source generation.

---

## The 8-Package Ecosystem Suite

| Package | Role |
|---|---|
| `EricksonLopez.SharedKernel` | Core DDD primitives (`Entity<TId>`, `AggregateRoot<TId>`, `DomainEvent`, `IEntityId<TSelf>`, `OperationTimeContext`) |
| `EricksonLopez.SharedKernel.Persistence` | Compile-time persistence schema metadata (`[Table]`, `[Column]`, `[Audit]`, `[TenantScoped]`, `EntityMetadata`) |
| `EricksonLopez.SharedKernel.EntityFrameworkCore` | `DomainEventsInterceptor`, `StrongIdValueConverter<TId, TValue>`, `EntityEqualityComparer<TId>` |
| `EricksonLopez.SharedKernel.Dapper` | `StrongIdTypeHandler<TSelf, TValue>`, `EntityIdTypeHandler<TId>`, `DapperBclTypeHandlerRegistry` |
| `EricksonLopez.SharedKernel.Json` | `SharedKernelJsonModifiers` and `StrongIdJsonConverter*` |
| `EricksonLopez.SharedKernel.OpenTelemetry` | `OpenTelemetryDomainEventDispatcher` and `SharedKernelInstrumentation` |
| `EricksonLopez.SharedKernel.SourceGenerators` | `DapperRegistrationGenerator` and `MetadataSourceGenerator` (`netstandard2.0`) |
| `EricksonLopez.SharedKernel.Testing` | `DomainEventCollector` and `AggregateRootTestExtensions` |

---

## Intentionally Discarded Responsibilities (Boundary Guards)

- No generic `IRepository<T>` or `IUnitOfWork` ([ADR-018](../adr/adr-018-rejection-of-generic-repository.md), [ADR-019](../adr/adr-019-rejection-of-unit-of-work.md)).
- No `Result<T>` / `Error` in Core (`EricksonLopez.Result`, [ADR-014](../adr/adr-014-removal-of-result-dependency.md)).
- No `ValueObject` base class in Core (`EricksonLopez.DomainPrimitives`, [ADR-017](../adr/adr-017-extraction-of-valueobject.md)).
