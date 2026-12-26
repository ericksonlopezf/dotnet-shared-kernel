# Master Catalog of Discarded Architectural Decisions (ADR Discards)

> **Repository:** `EricksonLopez.SharedKernel` (`v5.0.0`)  
> **Role:** Foundation Tier 0 Domain Primitives  
> **Scope:** Clean Architecture, DDD, Native AOT, Performance Engineering

This document consolidates all formal architectural rejections and discards across `ADR-001`–`ADR-037`.

---

## Summary Matrix of Discarded Features

| ID | Concept / Pattern | Reason for Discard | Correct Architectural Home | Formal ADR |
|---|---|---|---|---|
| **D01** | Generic Repository (`IRepository<T>`) | Persistence ignorance violation; damages DDD aggregate boundaries. | Infrastructure Layer of Consumer | [ADR-018](adr/adr-018-rejection-of-generic-repository.md) |
| **D02** | Unit of Work (`IUnitOfWork`) | Transaction coordination belongs to `DbContext` / consumer UoW. | Infrastructure Layer of Consumer | [ADR-019](adr/adr-019-rejection-of-unit-of-work.md) |
| **D03** | Auditing Traits (`IAuditable`, `CreatedAt`, `CreatedBy`) | Persistence metadata disguised as domain (`Auditable*` in `v5.0.0` slated for `v6.0.0` extraction). | `.Persistence` `[Audit]` / Interceptors | [ADR-020](adr/adr-020-rejection-of-auditing-fields.md) |
| **D04** | Multi-Tenancy (`ITenant`, `TenantId`) | Not universally applicable in `L0-Core`; declarative `[TenantScoped]` lives in `.Persistence` (`ADR-037`). | Consumer / `.Persistence` | [ADR-021](adr/adr-021-rejection-of-tenancy.md) |
| **D05** | Security / User Identity (`ICurrentUser`, `UserId`, `Claims`) | Domain models business logic, not HTTP authentication or JWT claims. | Application & Infrastructure Layers | [ADR-022](adr/adr-022-rejection-of-security-abstractions.md) |
| **D06** | Soft Delete (`ISoftDeletable`, `DeletedAt`) | Persistence detail (`Auditable*` soft-delete properties in `v5.0.0` slated for `v6.0.0` extraction). | Consumer Domain State / Infrastructure | [ADR-023](adr/adr-023-rejection-of-soft-delete.md) |
| **D07** | Custom Clock (`IClock`, `IDateTimeProvider`) | Redundant with BCL `System.TimeProvider` (`OperationTimeContext` slated for `v6.0.0` retirement). | BCL `System.TimeProvider` | [ADR-024](adr/adr-024-rejection-of-clock-abstraction.md) |
| **D08** | Domain Service Marker (`IDomainService`) | Empty marker interface adds zero behavioral value. | Consumer Domain Layer | [ADR-025](adr/adr-025-rejection-of-domain-service-marker.md) |
| **D09** | Business Rule Abstractions (`IBusinessRule`, `IDomainRule`) | Overlaps with Guard Clauses, `EricksonLopez.Result`, and `Specification`. | Guard Clauses / Result / Specification | [ADR-026](adr/adr-026-rejection-of-business-rules.md) |
| **D10** | Value Object Base Class (Reflection-based) | Boxing overhead on struct types; C# records solve this natively. | `EricksonLopez.DomainPrimitives.Abstractions` / C# records | [ADR-003](adr/adr-003-value-object-boxing.md), [ADR-017](adr/adr-017-extraction-of-valueobject.md) |
| **D11** | Specification Pattern (`Specification<T>`) | `Expression.Compile()` emits IL (`IL3050`), incompatible with Native AOT. | `EricksonLopez.Specification` | [ADR-008](adr/adr-008-rejection-of-specification.md) |
| **D12** | Thread-Safe Event Queue (`ConcurrentQueue<IDomainEvent>`) | Eager allocation on read-only aggregates; aggregates are single-threaded consistency boundaries. | Keep `List<IDomainEvent>?` lazy | [ADR-011](adr/adr-011-rejection-of-concurrent-queue.md) |
| **D13** | Domain Error Types (`DomainError`, `Error`) | Extracted into functional error library to avoid cross-tier coupling. | `EricksonLopez.Result` | [ADR-012](adr/adr-012-domain-error-omission.md), [ADR-014](adr/adr-014-removal-of-result-dependency.md) |
| **D14** | ORM Proxy Unboxing (`GetUnproxiedType()`) | Leaked Castle DynamicProxy into domain layer. | `.EntityFrameworkCore` `EntityEqualityComparer` | [ADR-015](adr/adr-015-rejection-of-proxy-unboxing.md) |
| **D15** | Keyset / Offset Pagination (`PagedList<T>`) | Application/presentation concern. | `EricksonLopez.Pagination` | [ADR-016](adr/adr-016-extraction-of-pagination.md) |
| **D16** | Outbox Message Entity (`OutboxMessage`) | Infrastructure transactional persistence pattern. | `EricksonLopez.Outbox` | [ADR-032](adr/adr-032-outbox-pattern-ecosystem-boundary.md) |
| **D17** | Messaging Bus / Dispatcher (`IEventBus`) | Distributed transport infrastructure concern. | `EricksonLopez.Messaging` | Ecosystem Topology |
| **D18** | Mediator / CQRS (`ICommand`, `IQuery`, `IMediator`) | In-process application orchestration pattern. | `EricksonLopez.Mediator` | Ecosystem Topology |
| **D19** | Object Mapper (`IMapper`) | Data transformation concern for DTOs and view models. | `EricksonLopez.Mapper` | Ecosystem Topology |
| **D20** | SQL Builder / Query Generator | Database query construction infrastructure. | `EricksonLopez.SqlBuilder` | Ecosystem Topology |
| **D21** | Integration Event Metadata in `DomainEvent` | Headers, `CorrelationId`, and envelopes belong in `EricksonLopez.Events.Contracts` / `EricksonLopez.Events`. | `EricksonLopez.Events` | [ADR-035](adr/adr-035-events-contracts-tier-0-foundation-boundary.md) |
| **D22** | Service Locator / Ambient DI | Anti-pattern; hides dependencies and introduces global mutable state. | Constructor Injection | [Anti-Patterns](anti-patterns.md) |
| **D23** | Concurrency Tokens in `L0-Core` | ORM optimistic concurrency detail; `.Persistence` provides `EntityMetadata.ConcurrencyToken` / `AuditFieldType.Version`. | `.Persistence` / Infrastructure | [ADR-037](adr/adr-037-persistence-metadata-architecture.md) |
| **D24** | Roslyn Source Generators in Core Package | Keeps `L0-Core` free of Roslyn toolchain dependencies. | `EricksonLopez.SharedKernel.SourceGenerators` | [ADR-034](adr/adr-034-coexistence-source-generators-vs-runtime-domain-abstractions.md) |
| **D25** | Logging Abstractions (`ILogger`) | Cross-cutting infrastructure concern. | `Microsoft.Extensions.Logging.Abstractions` | Ecosystem Topology |
| **D26** | Caching Abstractions (`ICache`) | Infrastructure storage and expiration concern. | `IMemoryCache` / Distributed Cache | [ADR-036](adr/adr-036-rejection-of-custom-caching-abstraction.md) |
| **D27** | Heavyweight Generic Entity CRUD Interfaces | Overengineering; `IEntity`/`IEntity<TId>` remain slated for `v6.0.0` reconciliation. | Aggregate-Specific Repositories | [ADR-027](adr/adr-027-rejection-of-generic-entity-interface.md) |
| **D28** | Domain Exceptions (`DomainException`) | Violates Result-first determinism and allocates stack traces for business rules. | `EricksonLopez.Result` | [ADR-028](adr/adr-028-result-first-architecture-over-domain-exceptions.md) |

---

## Architectural Principles Enforced by Discards

1. **Tier 0 Foundation:** `EricksonLopez.SharedKernel` depends **only** on the .NET BCL and Tier-0 `EricksonLopez.Events.Contracts` (`3.0.0`, [ADR-035](adr/adr-035-events-contracts-tier-0-foundation-boundary.md)).
2. **Zero Allocation by Default:** Read-only aggregate hydration produces `0 B` of event-collection heap allocation.
3. **Native AOT & Trimming Discipline:** Runtime assemblies target `IsAotCompatible=true` and `IsTrimmable=true` (`TreatWarningsAsErrors=true`).
4. **Single-Responsibility Micro-Libraries:** Concerns are segregated across focused packages rather than a monolithic package.
