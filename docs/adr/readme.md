# Architectural Decision Records (ADRs)

This directory documents all architectural decision records (`ADR-001` through `ADR-037`) for `EricksonLopez.SharedKernel`.

---

## Index of Decisions

| ADR | Title | Documented Status |
|---|---|---|
| [ADR-001](adr-001-result-pattern.md) | Result Pattern Integration Strategy | Superseded by `ADR-014` |
| [ADR-002](adr-002-zero-functional-dependencies.md) | Zero Functional Dependencies Policy | Superseded by `ADR-009` / Amended by `ADR-035` |
| [ADR-003](adr-003-value-object-boxing.md) | Value Object Struct vs Class Boxing Policy | Accepted |
| [ADR-004](adr-004-validation-error-design.md) | Validation Error Design | Accepted |
| [ADR-005](adr-005-result-pattern-allocations.md) | Result Pattern Zero-Allocation Policy | Superseded by `ADR-014` |
| [ADR-006](adr-006-performance-analysis.md) | Performance Analysis & Benchmark Gates | Accepted |
| [ADR-007](adr-007-native-aot-compatibility.md) | NativeAOT & Trimming Compatibility | Accepted |
| [ADR-008](adr-008-rejection-of-specification.md) | Rejection of Specification Pattern in Tier-0 | Accepted |
| [ADR-009](adr-009-target-framework-strategy.md) | Target Framework Strategy (Pure `.NET 10 LTS`) | Accepted |
| [ADR-010](adr-010-lazy-allocation-domain-events.md) | Lazy Allocation for Domain Events | Accepted |
| [ADR-011](adr-011-rejection-of-concurrent-queue.md) | Rejection of ConcurrentQueue for Domain Events | Accepted |
| [ADR-012](adr-012-domain-error-omission.md) | Domain Error Omission in Core | Superseded by `ADR-028` |
| [ADR-013](adr-013-entity-id-initialization.md) | Entity ID Initialization & Immutability | Superseded (see Active Tensions) |
| [ADR-014](adr-014-removal-of-result-dependency.md) | Decoupling Direct Result Dependency | Accepted |
| [ADR-015](adr-015-rejection-of-proxy-unboxing.md) | Rejection of Proxy Unboxing | Accepted |
| [ADR-016](adr-016-extraction-of-pagination.md) | Extraction of Pagination to Application Layer | Accepted |
| [ADR-017](adr-017-extraction-of-valueobject.md) | Extraction of Complex Value Objects | Accepted |
| [ADR-018](adr-018-rejection-of-generic-repository.md) | Rejection of Generic Repository Pattern | Rejected |
| [ADR-019](adr-019-rejection-of-unit-of-work.md) | Unit of Work Boundary Strategy | Rejected |
| [ADR-020](adr-020-rejection-of-auditing-fields.md) | Rejection of Intrusive Auditing Fields in Core Entity | Rejected (see Active Tensions) |
| [ADR-021](adr-021-rejection-of-tenancy.md) | Rejection of Multi-Tenancy Coupling in Core | Rejected (amended for `.Persistence` by `ADR-037`) |
| [ADR-022](adr-022-rejection-of-security-abstractions.md) | Rejection of Security Abstractions in Domain | Rejected |
| [ADR-023](adr-023-rejection-of-soft-delete.md) | Rejection of Implicit Soft Delete | Rejected (see Active Tensions) |
| [ADR-024](adr-024-rejection-of-clock-abstraction.md) | Rejection of Custom Clock Abstraction (Use TimeProvider) | Rejected (see Active Tensions) |
| [ADR-025](adr-025-rejection-of-domain-service-marker.md) | Rejection of Domain Service Marker Interfaces | Rejected |
| [ADR-026](adr-026-rejection-of-business-rules.md) | Rejection of Custom Business Rules Engine | Rejected |
| [ADR-027](adr-027-rejection-of-generic-entity-interface.md) | Rejection of Generic Entity Interfaces | Rejected (see Active Tensions) |
| [ADR-028](adr-028-result-first-architecture-over-domain-exceptions.md) | Result-First Architecture over Domain Exceptions | Accepted |
| [ADR-029](adr-029-mutation-testing-bcl-redundancy-policy.md) | Mutation Testing BCL Redundancy Policy | Accepted |
| [ADR-030](adr-030-method-scenario-result-test-naming.md) | `Method_Scenario_Result` Test Naming Convention | Accepted |
| [ADR-031](adr-031-sync-dispatcher-policy.md) | Synchronous Dispatcher Policy | Accepted (see Active Tensions) |
| [ADR-032](adr-032-outbox-pattern-ecosystem-boundary.md) | Outbox Pattern Ecosystem Boundary | Accepted |
| [ADR-033](adr-033-domain-modeling-taxonomy-strong-ids-vs-domain-primitives-vs-value-objects.md) | Domain Modeling Taxonomy: Strong IDs vs Primitives vs Value Objects | Accepted (see Active Tensions) |
| [ADR-034](adr-034-coexistence-source-generators-vs-runtime-domain-abstractions.md) | Source Generators vs Runtime Domain Abstractions | Accepted |
| [ADR-035](adr-035-events-contracts-tier-0-foundation-boundary.md) | Events Contracts Tier-0 Foundation Boundary | Accepted |
| [ADR-036](adr-036-rejection-of-custom-caching-abstraction.md) | Rejection of Custom Caching Abstractions | Accepted |
| [ADR-037](adr-037-persistence-metadata-architecture.md) | Persistence Metadata Submodule Architecture | Accepted |

---

## Active Architectural Tensions & `v6.0.0` Remediation Plan

The `v5.0.0` architecture review identified active divergences between `src/` in `v5.0.0` and ratified ADRs. Because `v5.0.x` strictly preserves binary and source compatibility (and zero `[Obsolete]` attributes in `src/`), breaking cleanups are scheduled for `v6.0.0`:

| ADR | Active Tension in `v5.0.0` `src/` | Horizon 1 (`v5.0.x`) / Horizon 2 (`v6.0.0`) Resolution |
|---|---|---|
| **ADR-013** | `Entity<TId>.cs` still declares `public TId Id { get; protected init; }` and `protected Entity() { Id = default!; }`, bypassing constructor-only ID immutability. | Retained in `v5.0.0` for compatibility; scheduled for constructor-only enforcement in `v6.0.0`. |
| **ADR-020** | Auditing traits (`IAuditableEntity`, `AuditableEntity<TId>`, `AuditableAggregateRoot<TId>`) ship in `EricksonLopez.SharedKernel` despite `ADR-020` rejecting them. | Documented as slated for extraction/removal in `v6.0.0` in favor of `[Audit]` metadata composition (`ADR-037`). |
| **ADR-023** | Soft-delete fields (`DeletedAt`, `DeletedBy`, `IsDeleted`, `SetDeleted`, `MarkDeleted`, `MarkAsDeleted`) ship on `AuditableEntity<TId>` and `AuditableAggregateRoot<TId>` in `L0-Core`. | Scheduled for extraction/removal alongside `AuditableEntity<TId>` in `v6.0.0`. |
| **ADR-024** | `OperationTimeContext` / `OperationTimeScope` (`AsyncLocal` ambient clock) ship in `EricksonLopez.SharedKernel`, and `DomainEvent()` calls `OperationTimeContext.CurrentOrUtcNow()`. | Double-dispose idempotency hardened in `v5.0.x`; scheduled for retirement in `v6.0.0` in favor of `System.TimeProvider`. |
| **ADR-027** | Both `IEntity` and `IEntity<TId>` ship in `EricksonLopez.SharedKernel` despite `ADR-027` rejecting `IEntity<TId>`. | `IEntity` removal and `IEntity<TId>` reconciliation scheduled for `v6.0.0`. |
| **ADR-031** | `ADR-031` text describes `.DispatchAsync(...).GetAwaiter().GetResult()`, whereas `v4.0.0+` `DomainEventsInterceptor.SavingChanges` invokes synchronous `IDomainEventDispatcher.Dispatch(...)` (default DIM throws `NotSupportedException`). | XML docs and user documentation updated in `v5.0.x`; `ADR-031` superseding/alignment tracked for `v6.0.0`. |
| **ADR-033** | `ADR-033` states `EricksonLopez.SharedKernel` exposes `IStrongId<T>` / `StrongId<TSelf, TValue>`, whereas `v5.0.0` `SharedKernel` exposes `IEntityId` / `IEntityId<TSelf>` (`Guid`-only) and `IStrongId<TSelf, TValue>` lives in `EricksonLopez.DomainPrimitives.Abstractions` (`4.0.0`). | Strong-ID contract unification scheduled for `v6.0.0` (`ADR-AUDIT-0001`). |
| **ADR-037** | `.Persistence` implements `[Table]`, `[Column]`, `[Audit]`, `[TenantScoped]`, `EntityMetadata`, and `PropertyMetadata`, while `MetadataSourceGenerator` initially fell back to type/property name conventions without reading those attributes. | Attribute fidelity (`[Table]`, `[Column]`, `[Audit]`, `[TenantScoped]`) and incremental caching fixed additively in `v5.0.x`. |
