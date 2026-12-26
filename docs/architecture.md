# Architecture & Design Overview — `EricksonLopez.SharedKernel` (`v5.0.0`)

This document defines the architectural topology, memory invariants, and Clean Architecture boundary contracts of the 8-package `EricksonLopez.SharedKernel` suite on `.NET 10 LTS` (`net10.0`, with `netstandard2.0` for Roslyn incremental source generators).

---

## 1. Package & Clean Architecture Topology (`flowchart TD`)

`EricksonLopez.SharedKernel` is the innermost Tier-0 foundation substrate, depending strictly on the .NET BCL and `EricksonLopez.Events.Contracts` (`3.0.0`, [ADR-035](adr/adr-035-events-contracts-tier-0-foundation-boundary.md)).

```mermaid
flowchart TD
    subgraph Presentation ["Presentation Layer"]
        API["Minimal APIs / Endpoints"]
    end

    subgraph Application ["Application Layer"]
        Handlers["Command / Query Handlers"]
        Ports["Consumer Ports & IDomainEventDispatcher"]
    end

    subgraph Domain ["Domain Layer"]
        Aggregates["AggregateRoot&lt;TId&gt; / Entity&lt;TId&gt;"]
        Events["DomainEvent / IHasDomainEvents"]
        IDs["IEntityId&lt;TSelf&gt; / IStrongId&lt;TSelf, TValue&gt;"]
    end

    subgraph Tier0 ["SharedKernel Core & Compile-Time Metadata"]
        SK["EricksonLopez.SharedKernel (net10.0)"]
        EC["EricksonLopez.Events.Contracts (3.0.0)"]
        PERS["EricksonLopez.SharedKernel.Persistence (net10.0)"]
    end

    subgraph Infrastructure ["Infrastructure & Tooling Adapters"]
        EFC["EricksonLopez.SharedKernel.EntityFrameworkCore"]
        DAP["EricksonLopez.SharedKernel.Dapper"]
        JSN["EricksonLopez.SharedKernel.Json"]
        OTEL["EricksonLopez.SharedKernel.OpenTelemetry"]
        SG["EricksonLopez.SharedKernel.SourceGenerators (netstandard2.0)"]
        TST["EricksonLopez.SharedKernel.Testing"]
    end

    API --> Handlers
    Handlers --> Ports
    Handlers --> Aggregates
    Aggregates --> SK
    Events --> SK
    IDs --> SK
    SK --> EC
    PERS --> SK
    EFC --> SK
    DAP --> SK
    JSN --> SK
    OTEL --> SK
    TST --> SK
    SG -. "Compile-time .g.cs emission" .-> DAP
    SG -. "Compile-time .g.cs emission" .-> PERS
```

---

## 2. End-to-End Archetype I Flow (`flowchart LR`)

```mermaid
flowchart LR
    A["1. Identity Guard: Entity&lt;TId&gt;(TId)"] -->|"Non-default TId"| B["2. Aggregate Behavior: RaiseDomainEvent(IDomainEvent)"]
    B -->|"Lazy List&lt;IDomainEvent&gt;"| C["3. Interception: DomainEventsInterceptor"]
    C -->|"DrainDomainEvents()"| D["4. Telemetry: OpenTelemetryDomainEventDispatcher"]
    D -->|"DispatchAsync(IReadOnlyList&lt;IDomainEvent&gt;)"| E["5. Transport / Outbox / Bus"]
    F["Compile-Time: MetadataSourceGenerator & DapperRegistrationGenerator"] -->|"Zero-reflection registries"| G["Persistence: EntityMetadata & StrongIdTypeHandler&lt;,&gt;"]
```

---

## 3. Runtime Interaction Sequence (`sequenceDiagram`)

```mermaid
sequenceDiagram
    participant Handler as "Application Handler"
    participant Root as "AggregateRoot<TId>"
    participant Context as "DbContext"
    participant Interceptor as "DomainEventsInterceptor"
    participant OTel as "OpenTelemetryDomainEventDispatcher"
    participant Dispatcher as "IDomainEventDispatcher"

    Handler->>Root: "Invoke domain method -> RaiseDomainEvent(DomainEvent)"
    Handler->>Context: "SaveChangesAsync(ct)"
    Context->>Interceptor: "SavingChangesAsync(DbContextEventData)"
    alt "DomainEventDispatchTiming.AfterCommit (Default)"
        Interceptor->>Interceptor: "Record tracked IHasDomainEvents"
        Context->>Context: "Commit DB transaction"
        Context->>Interceptor: "SavedChangesAsync(SaveChangesCompletedEventData)"
        Interceptor->>Root: "DrainDomainEvents()"
        Interceptor->>OTel: "DispatchAsync(events, ct)"
        OTel->>Dispatcher: "DispatchAsync(events, ct)"
    else "DomainEventDispatchTiming.BeforeCommit"
        Interceptor->>Root: "DrainDomainEvents()"
        Interceptor->>OTel: "DispatchAsync(events, ct)"
        OTel->>Dispatcher: "DispatchAsync(events, ct)"
        Context->>Context: "Commit DB transaction"
    end
```

---

## 4. Aggregate Lifecycle & Lazy Domain Event Buffer (`stateDiagram-v2`)

Read-only entity hydration keeps `_domainEvents` `null` (`0 B` event heap allocation, [ADR-010](adr/adr-010-lazy-allocation-domain-events.md)). `DrainDomainEvents()` detaches the buffer atomically via `Interlocked.Exchange`.

```mermaid
stateDiagram-v2
    [*] --> Hydrated: "Constructed or hydrated (_domainEvents == null, 0 B)"
    Hydrated --> Buffered: "RaiseDomainEvent(IDomainEvent)"
    Buffered --> Buffered: "RaiseDomainEvent(IDomainEvent)"
    Buffered --> SnapshotCached: "Read DomainEvents property"
    SnapshotCached --> Buffered: "RaiseDomainEvent(IDomainEvent) invalidates snapshot"
    Buffered --> Drained: "DrainDomainEvents() via Interlocked.Exchange"
    SnapshotCached --> Drained: "DrainDomainEvents() reuses cached snapshot"
    Hydrated --> Drained: "DrainDomainEvents() returns Empty (0 B)"
    Drained --> Buffered: "RequeueDomainEvents(events) on rollback"
    Buffered --> Hydrated: "ClearDomainEvents()"
    Drained --> [*]
```

---

## 5. Contract Structural Model (`classDiagram`)

```mermaid
classDiagram
    class IEntity {
        <<interface>>
    }
    class IEntity~TId~ {
        <<interface>>
        +TId Id
    }
    class IEntityId {
        <<interface>>
        +Guid Value
        +bool IsEmpty
        +bool IsDefault
    }
    class IEntityId~TSelf~ {
        <<interface>>
        +Create(Guid value) TSelf
    }
    class IHasDomainEvents {
        <<interface>>
        +IReadOnlyList~IDomainEvent~ DomainEvents
        +ClearDomainEvents() void
        +DrainDomainEvents() IReadOnlyList~IDomainEvent~
        +RequeueDomainEvents(IEnumerable~IDomainEvent~) void
    }
    class IAggregateRoot {
        <<interface>>
    }
    class Entity~TId~ {
        <<abstract>>
        +TId Id
        +Equals(Entity~TId~) bool
        +GetHashCode() int
    }
    class AggregateRoot~TId~ {
        <<abstract>>
        +int PendingDomainEventsCount
        +RaiseDomainEvent(IDomainEvent) void
        +DrainDomainEvents() IReadOnlyList~IDomainEvent~
        +RequeueDomainEvents(IEnumerable~IDomainEvent~) void
    }
    class AuditableEntity~TId~ {
        <<abstract>>
        +DateTimeOffset CreatedAt
        +string CreatedBy
        +bool IsDeleted
        +MarkAsUpdated(Guid, DateTimeOffset) void
        +MarkAsDeleted(Guid, DateTimeOffset) void
    }
    class AuditableAggregateRoot~TId~ {
        <<abstract>>
        +DateTimeOffset CreatedAt
        +bool IsDeleted
        +MarkAsUpdated(Guid, DateTimeOffset) void
        +MarkAsDeleted(Guid, DateTimeOffset) void
    }
    class DomainEvent {
        <<abstract record>>
        +EventId Id
        +DateTimeOffset OccurredAt
    }

    IEntity <|-- IEntity~TId~
    IEntityId <|-- IEntityId~TSelf~
    IHasDomainEvents <|-- IAggregateRoot
    IEntity~TId~ <|.. Entity~TId~
    Entity~TId~ <|-- AggregateRoot~TId~
    IAggregateRoot <|.. AggregateRoot~TId~
    Entity~TId~ <|-- AuditableEntity~TId~
    AggregateRoot~TId~ <|-- AuditableAggregateRoot~TId~
```

---

## 6. Decision & Error Handling Tree (`flowchart TD`)

```mermaid
flowchart TD
    Start["Operation Invoked on SharedKernel"] --> CheckInput{"Valid Contract Preconditions?"}
    CheckInput -->|"default(TId), whitespace/null string, non-UTC offset, null arg"| GuardEx["Throw BCL Guard Exception (ArgumentException / ArgumentNullException)"]
    CheckInput -->|"Valid"| CheckPath{"Execution Path"}
    CheckPath -->|"Business Failure in Consumer Domain"| ResultPkg["Return Result / Error via EricksonLopez.Result (ADR-028)"]
    CheckPath -->|"Sync DbContext.SaveChanges()"| CheckSync{"IDomainEventDispatcher.Dispatch Implemented?"}
    CheckSync -->|"Default DIM (ADR-031)"| ThrowSync["Throw NotSupportedException (Use SaveChangesAsync)"]
    CheckSync -->|"Explicit Sync Impl"| CommitPath["Execute Sync Dispatch"]
    CheckPath -->|"Async SaveChangesAsync(ct)"| Timing{"DomainEventDispatchTiming"}
    Timing -->|"BeforeCommit"| PreDispatch["Drain + DispatchAsync before commit"]
    PreDispatch -->|"Dispatch or Save Fails"| Restore["Restore via RequeueDomainEvents()"]
    Timing -->|"AfterCommit (Default)"| PostCommit["Commit DB first -> Drain + DispatchAsync"]
    PostCommit -->|"Dispatch Fails"| Hook{"onDispatchError Provided?"}
    Hook -->|"Yes"| InvokeHook["Invoke onDispatchError(Exception, events)"]
    Hook -->|"No"| Propagate["Propagate Exception"]
```

---

## 7. Sovereign Invariants

1. **Zero Third-Party Dependencies in Core**: `EricksonLopez.SharedKernel` references only the .NET BCL and Tier-0 `EricksonLopez.Events.Contracts` (`3.0.0`).
2. **BCL Guard Exceptions Only (`ADR-028`)**: Domain/application business errors belong in `EricksonLopez.Result`; `SharedKernel` validates contract invariants via standard BCL exceptions.
3. **Lazy Domain Event Buffering (`ADR-010`)**: `AggregateRoot<TId>` keeps `_domainEvents` `null` until `RaiseDomainEvent` is called (`0 B` overhead on read-only hydration).
4. **Native AOT & Trimming Discipline**: All 7 runtime/adapter packages enforce `IsAotCompatible=true` and `IsTrimmable=true` with `TreatWarningsAsErrors=true`. Reflection-based convenience APIs (`RegisterFromAssembly*`, `RegisterByConvention`, `ConfigureStrongIdsFromAssembly*`, `StrongIdJsonConverter*`) carry explicit `[RequiresDynamicCode]` and `[RequiresUnreferencedCode]`.
