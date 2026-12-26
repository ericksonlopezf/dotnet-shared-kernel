# Functional Map & Topology — `EricksonLopez.SharedKernel` (`v5.0.0`)

> Canonical invariant-driven functional map synced with [Showcase Functional Map](showcase/functional-map.md) (`Archetype I`).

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

1. **Caller Preconditions**: `Entity<TId>(TId)` rejects `default(TId)` and whitespace/`'\0'` strings (`BC-019`); `DomainEvent` explicit/rehydration constructors reject empty IDs, `default` timestamps, and non-UTC offsets (`Offset != TimeSpan.Zero`, `BC-018`); `OperationTimeContext.BeginScope` normalizes timestamps to UTC and rejects `default`.
2. **Atomicity & Consistency Boundary**: `AggregateRoot<TId>` is single-threaded for mutations while `DrainDomainEvents()` uses `Interlocked.Exchange` for single-consumer detachment; `DomainEventsInterceptor` isolates per-`DbContext` tracking in `ConditionalWeakTable` guarded by `System.Threading.Lock` with `AfterCommit` (default, `BC-016`) or `BeforeCommit` rollback restoration.
3. **Failure Model (ADR-028)**: Tier-0 `SharedKernel` throws standard BCL guard exceptions (`ArgumentException`, `ArgumentNullException`, `KeyNotFoundException`, `NotSupportedException`) for contract violations and delegates expected business error modeling to `EricksonLopez.Result`. Default interface methods on `IHasDomainEvents.RequeueDomainEvents` (`BC-022`) and `IDomainEventDispatcher.Dispatch` (`BC-017`) fail closed with `NotSupportedException`.
4. **Temporal Semantics**: `DomainEvent` assigns time-ordered UUIDv7 `EventId.New()` and `OperationTimeContext.CurrentOrUtcNow()`; `OperationTimeScope` pops `AsyncLocal<ImmutableStack<ScopeToken>?>` idempotently on disposal; `DateTimeOffsetTypeHandler` normalizes `DateTime` and offset-less strings to UTC.
5. **Safety & Liveness Under Concurrency**: `0 B` read-path hydration (`_domainEvents == null`), `O(n + m)` atomic all-or-nothing `RequeueDomainEvents`, thread-safe `LazyInitializer.EnsureInitialized` in `EntityMetadata`, bounded `1024`-entry cache in `StrongIdJsonConverterFactory`, and `Activity.Current` restoration in `OpenTelemetryDomainEventDispatcher`.

---

## 3. Domain Event Raising & Persistence Sequence

```mermaid
sequenceDiagram
    participant Aggregate as "AggregateRoot<TId>"
    participant Repo as "Consumer Repository"
    participant Context as "DbContext"
    participant Interceptor as "DomainEventsInterceptor"
    participant Dispatcher as "IDomainEventDispatcher"

    Aggregate->>Aggregate: "RaiseDomainEvent(DomainEvent)"
    Repo->>Context: "SaveChangesAsync(ct)"
    Context->>Interceptor: "SavingChangesAsync / SavedChangesAsync"
    Interceptor->>Aggregate: "DrainDomainEvents()"
    Interceptor->>Dispatcher: "DispatchAsync(events, ct)"
```
