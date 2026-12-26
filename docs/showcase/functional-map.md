# Invariant-Driven Functional Map — `EricksonLopez.SharedKernel` (`v5.0.0`)

> **Architectural Archetype**: **Archetype I — Functional Primitives, Domain Modeling & Compile-Time Metaprogramming** (`EricksonLopez.SharedKernel`, `.Persistence`, `.EntityFrameworkCore`, `.Dapper`, `.Json`, `.OpenTelemetry`, `.Testing`, `.SourceGenerators`).

---

## 1. End-to-End Archetype I Transition Pipeline

```mermaid
flowchart LR
    S1["1. Identity & Precondition Guard\n(IEntityId&lt;TSelf&gt; / IStrongId&lt;TSelf, TValue&gt; / Entity&lt;TId&gt;)"]
    S2["2. Aggregate Invariant & Lazy Event Buffer\n(AggregateRoot&lt;TId&gt; / DomainEvent / OperationTimeContext)"]
    S3["3. Transactional Interception & Drain/Requeue\n(DomainEventsInterceptor / IHasDomainEvents)"]
    S4["4. Compile-Time Roslyn Generation\n(DapperRegistrationGenerator / MetadataSourceGenerator)"]
    S5["5. Boundary Mapping & Telemetry\n(Dapper / EF Core / Json / OpenTelemetry)"]
    S6["6. Deterministic Consumer & Test Verification\n(IDomainEventDispatcher / DomainEventCollector)"]

    S1 -->|"Validated non-default TId"| S2
    S2 -->|"Lazy IReadOnlyList&lt;IDomainEvent&gt;"| S3
    S3 -->|"Atomic DrainDomainEvents() / Requeue on failure"| S5
    S4 -->|"GeneratedMetadataRegistry & RegisterAllGeneratedStrongIds()"| S5
    S5 -->|"Activity spans, JSON payloads, DB params"| S6
```

---

## 2. Five Formal Invariant Axes

### Axis 1: Caller Preconditions
- **Entity Identity (`Entity<TId>`)**: `Entity(TId id)` rejects `default(TId)` (`Guid.Empty`, `0`, `null`) with `ArgumentException`; when `TId` is `string`, it also rejects whitespace-only strings and `'\0'` null characters (`BC-019`).
- **Domain Events (`DomainEvent`, `RaiseDomainEvent`)**: Explicit/rehydration constructors (`DomainEvent(EventId, DateTimeOffset)` and `DomainEvent(Guid, DateTimeOffset)`) require non-empty identifier, `occurredAt != default`, and strict UTC offset (`Offset == TimeSpan.Zero`, `BC-018`). `RaiseDomainEvent` rejects `null` via `ArgumentNullException.ThrowIfNull`.
- **Operation Time (`OperationTimeContext.BeginScope`)**: Rejects `default(DateTimeOffset)` and normalizes all supplied timestamps via `.ToUniversalTime()`.
- **Adapter Boundaries**: `DomainEventsInterceptor` checks `ArgumentNullException.ThrowIfNull(eventData)`; `EntityMetadata.GetColumn`/`TryGetColumn` reject `null` property names; `OpenTelemetryDomainEventDispatcher` rejects `null` lists and `null` elements inside `domainEvents`.

### Axis 2: Atomicity & Consistency Boundary
- **Single-Threaded Aggregate Consistency**: `AggregateRoot<TId>` is a single-threaded transactional consistency boundary (`RaiseDomainEvent` and `ClearDomainEvents` are intentionally non-locking).
- **Atomic Event Buffer Detachment**: `DrainDomainEvents()` uses `Interlocked.Exchange(ref _domainEvents, null)` and `Interlocked.Exchange(ref _cachedSnapshot, null)` so concurrent downstream consumers can drain a pending event batch at most once.
- **EF Core Commit Boundary (`DomainEventDispatchTiming`)**:
  - `AfterCommit` (default, `BC-016`): Pending entities are tracked per `DbContext` in `SavingChanges`/`SavingChangesAsync` inside a `ConditionalWeakTable<DbContext, ...>` guarded by `System.Threading.Lock`, and drained/dispatched only in `SavedChanges`/`SavedChangesAsync` after DB commit succeeds.
  - `BeforeCommit`: Events are drained and dispatched prior to commit; if dispatch or DB commit fails (`SaveChangesFailed`/`SaveChangesFailedAsync`), drained events are restored in original order via `IHasDomainEvents.RequeueDomainEvents`.

### Axis 3: Failure Model (`Result`/`Error` vs. Contract Guard Exceptions)
- **Tier-0 Guard Exceptions (ADR-028)**: Per [ADR-014](../adr/adr-014-removal-of-result-dependency.md) and [ADR-028](../adr/adr-028-result-first-architecture-over-domain-exceptions.md), `EricksonLopez.SharedKernel` has zero dependency on `EricksonLopez.Result` and throws only standard BCL guard exceptions (`ArgumentException`, `ArgumentNullException`, `KeyNotFoundException`, `NotSupportedException`, `DataException`, `InvalidCastException`, `JsonException`) for violated API contracts or invalid boundary conversions. Consumer domain/application workflows model expected business failures explicitly using `EricksonLopez.Result`.
- **Fail-Closed Default Interface Methods**:
  - `IHasDomainEvents.RequeueDomainEvents` throws `NotSupportedException` by default (`BC-022`) to prevent silent event loss during rollback.
  - `IDomainEventDispatcher.Dispatch` throws `NotSupportedException` by default (`BC-017` / ADR-031) to prevent sync-over-async deadlocks.
- **Post-Commit Error Hook**: `DomainEventsInterceptor` accepts an optional `Action<Exception, IReadOnlyList<IDomainEvent>>? onDispatchError` callback for `AfterCommit` dispatch failures.

### Axis 4: Temporal Semantics
- **Time-Ordered Event IDs**: `DomainEvent()` generates `EventId.New()` (UUIDv7) paired with `OperationTimeContext.CurrentOrUtcNow()`.
- **Ambient UTC Scope Stack (`OperationTimeContext`)**: Uses `AsyncLocal<ImmutableStack<ScopeToken>?>` with atomic idempotent `OperationTimeScope.Dispose()` (`Interlocked.Exchange` + out-of-order stack filtering) so nested async operations inherit deterministic frozen UTC timestamps without cross-request leakage.
- **Dapper Date/Time UTC Normalization**: `DateTimeOffsetTypeHandler` normalizes `DateTime` (`Local`/`Unspecified`) and offset-less strings to UTC (`TimeSpan.Zero`) while preserving explicit `DateTimeOffset` offsets.

### Axis 5: Safety & Liveness Guarantees Under Concurrency & Failures
- **Zero-Allocation Read Path**: Unmutated aggregates keep `_domainEvents == null`; `DrainDomainEvents()` returns `ReadOnlyDomainEventList.Empty` (`0 B` allocation) and `PendingDomainEventsCount` returns `0` without allocating.
- **Rollback Event Integrity**: `AggregateRoot<TId>.RequeueDomainEvents` validates all incoming items (`null`, intra-batch duplicate `EventId`, or collision with already-queued `EventId`) in `O(n + m)` before mutating `_domainEvents`, guaranteeing atomic all-or-nothing restoration ahead of newly raised events.
- **Thread-Safe Lazy Metadata Indexing**: `EntityMetadata.ColumnIndex` uses the three-argument `LazyInitializer.EnsureInitialized(ref _columnIndex, ref _columnIndexLock, ...)` overload so concurrent readers never observe duplicate initialization or torn dictionaries.
- **Bounded Converter Cache**: `StrongIdJsonConverterFactory` caps its `ConcurrentDictionary<Type, JsonConverter>` cache at `1024` entries to prevent unbounded memory growth under dynamic type loads.
- **Activity Context Isolation**: `OpenTelemetryDomainEventDispatcher` captures `priorActivity = Activity.Current` and restores it unconditionally in `finally`, preventing span leaks across async continuations.

---

## 3. Per-Transition Contracts

| Stage | Input Type | Responsible Component | Observable Mutation / Effect | Output Type |
|---|---|---|---|---|
| **1. Identity & Precondition Guard** | `Guid`, `string`, `int`, `long` | `IEntityId<TSelf>`, `IStrongId<TSelf, TValue>`, `Entity<TId>(TId)` | Validates non-default / non-whitespace / non-null-char ID; freezes `Id` | `Entity<TId>` / `TSelf` |
| **2. Invariant Mutation & Event Buffering** | Domain command args, `OperationTimeContext.CurrentOrUtcNow()` | `AggregateRoot<TId>`, `AuditableAggregateRoot<TId>`, `DomainEvent` | Updates aggregate state & audit fields; lazily appends immutable `DomainEvent` | `AggregateRoot<TId>` with pending `_domainEvents` |
| **3. Interception & Atomic Drain** | Tracked `DbContext` entries | `DomainEventsInterceptor`, `IHasDomainEvents` | Records entities (`AfterCommit`) or detaches buffer via `Interlocked.Exchange`; restores on failure via `RequeueDomainEvents` | `IReadOnlyList<IDomainEvent>` |
| **4. Compile-Time Generation** | `IStrongId<,>` types + `[Table]`/`[Column]`/`[Audit]`/`[TenantScoped]` entities | `DapperRegistrationGenerator`, `MetadataSourceGenerator` | Emits `RegisterAllGeneratedStrongIds()` and `GeneratedMetadataRegistry.GetAllRawMetadata()` at build time | Generated `.g.cs` static registries |
| **5. Boundary Mapping & Telemetry** | `TSelf`, `IReadOnlyList<IDomainEvent>`, `EntityMetadata` | `StrongIdTypeHandler<,>`, `EntityIdTypeHandler<>`, `StrongIdValueConverter<,>`, `SharedKernelJsonModifiers`, `OpenTelemetryDomainEventDispatcher` | Maps DB params, strips legacy JSON aliases, emits `Activity` spans + `Counter`/`Histogram` metrics | Persisted rows, JSON UTF-8, OTel telemetry |
| **6. Dispatch & Test Verification** | `IReadOnlyList<IDomainEvent>` or `IHasDomainEvents` | `IDomainEventDispatcher`, `DomainEventCollector`, `AggregateRootTestExtensions` | Dispatches batch async; or captures snapshot in `DomainEventCollector` for `ExpectEvent<TEvent>` | `ValueTask` / verified `TEvent` |

---

## 4. Runtime Sequence & Aggregate State Machine (Mermaid 12)

```mermaid
sequenceDiagram
    participant App as "Application Handler"
    participant Agg as "AggregateRoot<TId>"
    participant Ctx as "DbContext"
    participant Int as "DomainEventsInterceptor"
    participant OTel as "OpenTelemetryDomainEventDispatcher"
    participant Inner as "IDomainEventDispatcher"

    App->>Agg: "Execute domain behavior -> RaiseDomainEvent(DomainEvent)"
    App->>Ctx: "SaveChangesAsync(ct)"
    Ctx->>Int: "SavingChangesAsync(DbContextEventData)"
    alt "BeforeCommit"
        Int->>Agg: "DrainDomainEvents()"
        Int->>OTel: "DispatchAsync(events, ct)"
        OTel->>Inner: "DispatchAsync(events, ct)"
    else "AfterCommit (Default)"
        Int->>Int: "Track IHasDomainEvents in ConditionalWeakTable"
        Ctx->>Ctx: "Commit transaction"
        Ctx->>Int: "SavedChangesAsync(SaveChangesCompletedEventData)"
        Int->>Agg: "DrainDomainEvents()"
        Int->>OTel: "DispatchAsync(events, ct)"
        OTel->>Inner: "DispatchAsync(events, ct)"
    end
```

```mermaid
stateDiagram-v2
    [*] --> Hydrated: "Entity hydrated (_domainEvents == null, 0 B)"
    Hydrated --> Buffered: "RaiseDomainEvent(IDomainEvent)"
    Buffered --> Buffered: "RaiseDomainEvent(IDomainEvent)"
    Buffered --> SnapshotCached: "read DomainEvents"
    SnapshotCached --> Buffered: "RaiseDomainEvent(IDomainEvent) invalidates cache"
    Buffered --> Drained: "DrainDomainEvents() via Interlocked.Exchange"
    SnapshotCached --> Drained: "DrainDomainEvents() reuses cached snapshot"
    Hydrated --> Drained: "DrainDomainEvents() returns Empty (0 B)"
    Drained --> Buffered: "RequeueDomainEvents(events) on rollback"
    Buffered --> Hydrated: "ClearDomainEvents()"
    Drained --> [*]
```
