# API Reference — `EricksonLopez.SharedKernel` (`v5.0.0`)

> **Microsoft Learn-Grade Contract Reference**: Every entry below follows the canonical 12-section contract specification derived directly from `src/` AST and XML documentation across all 8 packages in `EricksonLopez.SharedKernel.slnx`. For the full flat AST table, see [API Inventory](showcase/api-inventory.md).

---

## `EricksonLopez.SharedKernel.Entity<TId>`

### 1. Signature
```csharp
public abstract class Entity<TId> : IEntity<TId>, IEquatable<Entity<TId>>
    where TId : notnull, IEquatable<TId>
{
    public TId Id { get; protected init; }
    protected Entity();
    protected Entity(TId id);
    public virtual bool Equals(Entity<TId>? other);
    public override bool Equals(object? obj);
    public override int GetHashCode();
    public static bool operator ==(Entity<TId>? left, Entity<TId>? right);
    public static bool operator !=(Entity<TId>? left, Entity<TId>? right);
}
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `TId` | `notnull, IEquatable<TId>` | Strongly-typed identifier generic type parameter. | Prefer `readonly record struct` implementing `IEntityId<T>` or `IStrongId<,>`. | Type parameter |
| `id` | `TId` | Non-default entity identifier. | Must satisfy `!= default(TId)`; if `string`, must be non-whitespace with no `'\0'` (`BC-019`). | Required |
| `other` | `Entity<TId>?` | Nullable entity instance compared for runtime-type and identity equality. | Returns `false` when `null` or runtime types differ. | Required (`Equals`) |

### 3. Returns
`Equals` and `==`/`!=` return `bool` (`true` only when runtime `GetType()` matches, neither identity is `default`/`IsEmpty`/whitespace, and `EqualityComparer<TId>.Default.Equals(Id, other.Id)` holds). `GetHashCode()` returns `HashCode.Combine(GetType(), Id)`.

### 4. Exceptions & Failure Contracts
- `ArgumentException`: Thrown by `Entity(TId id)` if `id` equals `default(TId)`, or if `id is string s` and `string.IsNullOrWhiteSpace(s)` or `s.Contains('\0')`.
- Does not return `Result` (Tier-0 guard exception per ADR-028).

### 5. Remarks
- `protected Entity()` sets `Id = default!` for EF Core/serializer materialization (`protected init` retained until `v6.0.0`, ADR-013).
- `Equals` delegates proxy unwrapping to `EntityEqualityComparer<TId>` in `.EntityFrameworkCore` (`BC-021`).
- `IsAotCompatible=true` and `IsTrimmable=true` on `net10.0`.

### 6. Basic Example
```csharp
using System;
using EricksonLopez.SharedKernel;

public sealed class Product : Entity<Guid>
{
    public string Name { get; }
    public Product(Guid id, string name) : base(id) => Name = name;
}
```

### 7. Advanced Example
```csharp
using System;
using EricksonLopez.SharedKernel;

public sealed class TenantRecord : Entity<string>
{
    private TenantRecord() { }
    public TenantRecord(string id) : base(id) { }
    public static TenantRecord Rehydrate(string id) => new() { Id = id };
}
```

### 8. Best Practices
- Always pass a non-default identifier via `base(id)` in domain constructors; reserve `protected Entity()` exclusively for ORM hydration.
- Model `TId` as a `readonly record struct` implementing `IEntityId<TSelf>` or `IStrongId<TSelf, TValue>`.

### 9. Performance Profile
`Equals` executes in `O(1)` time with `0 B` heap allocation; `GetHashCode()` executes in `~1.8 ns` (`0 B` allocation) using generic `HashCode.Combine`.

### 10. Common Errors
- **Error**: `ArgumentException: Entity identity cannot be default.` -> **Fix**: Generate a non-empty identifier (e.g., `Guid.CreateVersion7()`) before calling `base(id)`.

### 11. When to Use
Use for any domain object whose lifecycle is defined by persistent identity rather than structural attributes alone.

### 12. When NOT to Use
Do not use for transactional consistency roots that emit domain events (inherit `AggregateRoot<TId>` instead) or structural value concepts (use C# `record` / `readonly record struct` or `EricksonLopez.ValueObjects`).

---

## `EricksonLopez.SharedKernel.AggregateRoot<TId>`

### 1. Signature
```csharp
public abstract class AggregateRoot<TId> : Entity<TId>, IAggregateRoot
    where TId : notnull, IEquatable<TId>
{
    protected AggregateRoot();
    protected AggregateRoot(TId id);
    protected void RaiseDomainEvent(IDomainEvent domainEvent);
    public IReadOnlyList<IDomainEvent> DomainEvents { get; }
    public int PendingDomainEventsCount { get; }
    public void ClearDomainEvents();
    public IReadOnlyList<IDomainEvent> DrainDomainEvents();
    public void RequeueDomainEvents(IEnumerable<IDomainEvent> events);
}
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `id` | `TId` | Non-default aggregate identifier passed to `Entity<TId>(id)`. | Must satisfy `Entity<TId>` identity invariants. | Required |
| `domainEvent` | `IDomainEvent` | Domain event instance recorded via `RaiseDomainEvent`. | Must be non-null (`ArgumentNullException`). | Required |
| `events` | `IEnumerable<IDomainEvent>` | Event batch restored on rollback via `RequeueDomainEvents`. | Must be non-null (`ArgumentNullException`) with non-null elements and unique `EventId`s (`ArgumentException`). | Required |

### 3. Returns
`DrainDomainEvents()` and `DomainEvents` return `IReadOnlyList<IDomainEvent>` (returning a shared `0 B` empty list when no events exist). `PendingDomainEventsCount` returns `int`.

### 4. Exceptions & Failure Contracts
- `ArgumentNullException`: Thrown by `RaiseDomainEvent` if `domainEvent` is `null`, or by `RequeueDomainEvents` if `events` is `null`.
- `ArgumentException`: Thrown by `RequeueDomainEvents` if `events` contains `null`, duplicate `EventId`s within the batch, or an `EventId` already present in `_domainEvents`.

### 5. Remarks
- Single-threaded transactional boundary for mutations (`RaiseDomainEvent`, `ClearDomainEvents`, `RequeueDomainEvents`).
- `DrainDomainEvents()` detaches `_domainEvents` atomically via `Interlocked.Exchange` so downstream dispatchers never double-drain.
- `_domainEvents` remains `null` until the first `RaiseDomainEvent` call (`0 B` on read hydration, ADR-010).

### 6. Basic Example
```csharp
using System;
using EricksonLopez.SharedKernel;

public sealed record OrderCreatedEvent(Guid OrderId) : DomainEvent;

public sealed class Order : AggregateRoot<Guid>
{
    private Order(Guid id) : base(id) { }
    public static Order Create()
    {
        var order = new Order(Guid.CreateVersion7());
        order.RaiseDomainEvent(new OrderCreatedEvent(order.Id));
        return order;
    }
}
```

### 7. Advanced Example
```csharp
using System.Collections.Generic;
using EricksonLopez.Events.Contracts;
using EricksonLopez.SharedKernel;

public static class RollbackHelper
{
    public static void RestoreOnFailure(Order order, IReadOnlyList<IDomainEvent> drained)
    {
        if (order.PendingDomainEventsCount == 0 && drained.Count > 0)
        {
            order.RequeueDomainEvents(drained);
        }
    }
}
```

### 8. Best Practices
- Keep `RaiseDomainEvent` strictly inside aggregate methods after invariants succeed.
- Read `PendingDomainEventsCount` when checking event presence without triggering snapshot caching.

### 9. Performance Profile
Hydration and empty `DrainDomainEvents()` allocate `0 B` (`O(1)`). First `RaiseDomainEvent` allocates the internal `List<IDomainEvent>`; `RequeueDomainEvents` runs in `O(n + m)`.

### 10. Common Errors
- **Error**: Calling `RequeueDomainEvents` twice with the same event batch throws `ArgumentException` (`EventId` already exists). -> **Fix**: Only call `RequeueDomainEvents` once per failed dispatch attempt.

### 11. When to Use
Use as the base class for every DDD Aggregate Root defining a transactional consistency boundary.

### 12. When NOT to Use
Do not use for child entities inside an aggregate (use `Entity<TId>`) or when built-in audit/soft-delete columns are desired (use `AuditableAggregateRoot<TId>`).

---

## `EricksonLopez.SharedKernel.DomainEvent` & `DomainEventIdentityEqualityComparer`

### 1. Signature
```csharp
public abstract record DomainEvent : IDomainEvent
{
    public EventId Id { get; }
    public DateTimeOffset OccurredAt { get; }
    public Guid EventId => Id.Value;
    public DateTimeOffset OccurredOn => OccurredAt;
    protected DomainEvent();
    protected DomainEvent(EventId id, DateTimeOffset occurredAt);
    protected DomainEvent(Guid eventId, DateTimeOffset occurredOn);
}

public sealed class DomainEventIdentityEqualityComparer : IEqualityComparer<IDomainEvent>, IEqualityComparer<DomainEvent>
{
    public static DomainEventIdentityEqualityComparer Instance { get; }
    public bool Equals(IDomainEvent? x, IDomainEvent? y);
    public int GetHashCode(IDomainEvent obj);
    public bool Equals(DomainEvent? x, DomainEvent? y);
    public int GetHashCode(DomainEvent obj);
}
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `id` / `eventId` | `EventId` / `Guid` | Non-empty event identifier. | Must satisfy `!id.IsEmpty` / `eventId != Guid.Empty` (`ArgumentException`). | Required |
| `occurredAt` / `occurredOn` | `DateTimeOffset` | Non-default UTC timestamp. | Must satisfy `Offset == TimeSpan.Zero` (`BC-018`, `ArgumentException`). | Required |
| `x`, `y`, `obj` | `IDomainEvent?` / `DomainEvent?` | Event instances compared strictly by `Id`. | `GetHashCode` rejects `null` (`ArgumentNullException`). | Required |

### 3. Returns
`DomainEventIdentityEqualityComparer.Equals` returns `bool`; `GetHashCode` returns `int` (`obj.Id.GetHashCode()`).

### 4. Exceptions & Failure Contracts
- `ArgumentException`: Thrown by explicit/rehydration constructors when `id` is empty, timestamp is `default`, or `Offset != TimeSpan.Zero`.
- `ArgumentNullException`: Thrown by `GetHashCode` when `obj` is `null`.

### 5. Remarks
- Default `DomainEvent()` assigns `EventId.New()` (UUIDv7) and `OperationTimeContext.CurrentOrUtcNow()`.
- `EventId` and `OccurredOn` aliases can be stripped from JSON wire payloads via `SharedKernelJsonModifiers.IgnoreLegacyDomainEventAliases`.

### 6. Basic Example
```csharp
using System;
using EricksonLopez.SharedKernel;

public sealed record InvoiceIssuedEvent(Guid InvoiceId, decimal Amount) : DomainEvent;
```

### 7. Advanced Example
```csharp
using System;
using System.Collections.Generic;
using EricksonLopez.Events.Contracts;
using EricksonLopez.Events.Identifiers;
using EricksonLopez.SharedKernel;

public sealed record RehydratedOrderEvent : DomainEvent
{
    public RehydratedOrderEvent(Guid eventId, DateTimeOffset occurredOn) : base(eventId, occurredOn) { }
    public RehydratedOrderEvent(EventId id, DateTimeOffset occurredAt) : base(id, occurredAt) { }
}

public static class EventDeduplication
{
    public static HashSet<IDomainEvent> Deduplicate(IEnumerable<IDomainEvent> events)
        => new(events, DomainEventIdentityEqualityComparer.Instance);
}
```

### 8. Best Practices
- Always normalize timestamps via `.ToUniversalTime()` or `DateTimeOffset.UtcNow` before passing to explicit constructors.
- Reuse `DomainEventIdentityEqualityComparer.Instance` singleton rather than allocating new comparer instances.

### 9. Performance Profile
Record instantiation allocates only the immutable event record; `DomainEventIdentityEqualityComparer.Instance` performs `0 B` allocation identity checks (`O(1)`).

### 10. Common Errors
- **Error**: `ArgumentException: Domain event timestamp must be UTC` when passing `DateTimeOffset.Now`. -> **Fix**: Pass `DateTimeOffset.UtcNow` or `.ToUniversalTime()`.

### 11. When to Use
Use for all immutable domain events emitted inside `AggregateRoot<TId>` boundaries.

### 12. When NOT to Use
Do not use `DomainEvent` for cross-service transport envelopes; map to integration event contracts in `EricksonLopez.Events`.

---

## `EricksonLopez.SharedKernel.IEntityId`, `IEntityId<TSelf>`, `IHasDomainEvents`, `IAggregateRoot`, `IDomainEventDispatcher`

### 1. Signature
```csharp
public interface IEntityId
{
    Guid Value { get; }
    bool IsEmpty => Value == Guid.Empty;
    bool IsDefault => Value == Guid.Empty;
}

public interface IEntityId<TSelf> : IEntityId, IParsable<TSelf>, IEquatable<TSelf>
    where TSelf : struct, IEntityId<TSelf>
{
    static abstract TSelf Create(Guid value);
}

public interface IHasDomainEvents
{
    IReadOnlyList<IDomainEvent> DomainEvents { get; }
    void ClearDomainEvents() => DrainDomainEvents();
    IReadOnlyList<IDomainEvent> DrainDomainEvents();
    void RequeueDomainEvents(IEnumerable<IDomainEvent> events) => throw new NotSupportedException("RequeueDomainEvents is not implemented.");
}

public interface IAggregateRoot : IHasDomainEvents;

public interface IDomainEventDispatcher
{
    ValueTask DispatchAsync(IReadOnlyList<IDomainEvent> domainEvents, CancellationToken cancellationToken = default);
    void Dispatch(IReadOnlyList<IDomainEvent> domainEvents) => throw new NotSupportedException("Synchronous Dispatch is not supported.");
}
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `value` | `Guid` | Underlying GUID wrapped by `IEntityId<TSelf>.Create`. | Forwarded to strongly-typed identifier factory. | Required |
| `events` | `IEnumerable<IDomainEvent>` | Events to restore in `RequeueDomainEvents`. | Default DIM throws `NotSupportedException` (`BC-022`). | Required |
| `domainEvents` | `IReadOnlyList<IDomainEvent>` | Batch of drained events passed to `DispatchAsync`/`Dispatch`. | Synchronous `Dispatch` DIM throws `NotSupportedException` (`BC-017`). | Required |
| `cancellationToken` | `CancellationToken` | Cooperative cancellation token for `DispatchAsync`. | Honored during async dispatching. | `default` |

### 3. Returns
`IEntityId<TSelf>.Create` returns `TSelf`; `DrainDomainEvents` returns `IReadOnlyList<IDomainEvent>`; `DispatchAsync` returns `ValueTask`.

### 4. Exceptions & Failure Contracts
- `NotSupportedException`: Thrown by default interface methods `IHasDomainEvents.RequeueDomainEvents` (`BC-022`) and `IDomainEventDispatcher.Dispatch` (`BC-017` / ADR-031).

### 5. Remarks
- `IEntityId<TSelf>` enables zero-reflection `EntityIdTypeHandler<TId>` in `.Dapper`.
- `IDomainEventDispatcher` decouples EF Core/application layers from concrete mediator or outbox buses.

### 6. Basic Example
```csharp
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using EricksonLopez.Events.Contracts;
using EricksonLopez.SharedKernel;

public sealed class InlineDispatcher : IDomainEventDispatcher
{
    public ValueTask DispatchAsync(IReadOnlyList<IDomainEvent> domainEvents, CancellationToken cancellationToken = default)
        => ValueTask.CompletedTask;
}
```

### 7. Advanced Example
```csharp
using System;
using System.Diagnostics.CodeAnalysis;
using EricksonLopez.SharedKernel;

public readonly record struct ShipmentId(Guid Value) : IEntityId<ShipmentId>
{
    public static ShipmentId Create(Guid value) => new(value);
    public static ShipmentId Parse(string s, IFormatProvider? provider) => new(Guid.Parse(s, provider));
    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out ShipmentId result)
    {
        if (Guid.TryParse(s, provider, out var g)) { result = new(g); return true; }
        result = default;
        return false;
    }
}
```

### 8. Best Practices
- Always implement `DispatchAsync` asynchronously and avoid blocking on `.GetAwaiter().GetResult()`.
- Explicitly implement `RequeueDomainEvents` if writing a custom `IHasDomainEvents` class outside `AggregateRoot<TId>`.

### 9. Performance Profile
`ValueTask` return on `DispatchAsync` enables `0 B` synchronous fast-path completion when no async I/O is needed.

### 10. Common Errors
- **Error**: `NotSupportedException` from `DbContext.SaveChanges()`. -> **Fix**: Call `await dbContext.SaveChangesAsync(ct)` instead of synchronous `SaveChanges()`.

### 11. When to Use
Use `IHasDomainEvents` / `IDomainEventDispatcher` at Application/Infrastructure boundaries and `IEntityId<TSelf>` for zero-dependency `Guid` strong IDs.

### 12. When NOT to Use
Do not use `IEntityId<TSelf>` when integrating with `StrongIdValueConverter<TId, TValue>` or `StrongIdJsonConverterFactory`; those require `IStrongId<TSelf, TValue>` from `EricksonLopez.DomainPrimitives.Abstractions`.

---

## `EricksonLopez.SharedKernel.AuditableEntity<TId>`, `AuditableAggregateRoot<TId>`, `IAuditableEntity`, & `OperationTimeContext`

### 1. Signature
```csharp
public interface IAuditableEntity
{
    DateTimeOffset CreatedAt { get; }
    string? CreatedBy { get; }
    DateTimeOffset? LastModifiedAt { get; }
    string? LastModifiedBy { get; }
}

public abstract class AuditableAggregateRoot<TId> : AggregateRoot<TId>, IAuditableEntity
    where TId : notnull, IEquatable<TId>
{
    public DateTimeOffset CreatedAt { get; protected set; }
    public string? CreatedBy { get; protected set; }
    public DateTimeOffset? LastModifiedAt { get; protected set; }
    public string? LastModifiedBy { get; protected set; }
    public DateTimeOffset? UpdatedAt => LastModifiedAt;
    public string? UpdatedBy => LastModifiedBy;
    public DateTimeOffset? DeletedAt { get; protected set; }
    public string? DeletedBy { get; protected set; }
    public bool IsDeleted => DeletedAt.HasValue;
    public void SetCreated(DateTimeOffset createdAt, string? createdBy = null);
    public void SetModified(DateTimeOffset lastModifiedAt, string? lastModifiedBy = null);
    public void SetDeleted(DateTimeOffset deletedAt, string? deletedBy = null);
    public void MarkAsUpdated(Guid updatedBy, DateTimeOffset updatedAt);
    public void MarkAsUpdated(string? updatedBy, DateTimeOffset updatedAt);
    public void MarkAsDeleted(Guid deletedBy, DateTimeOffset deletedAt);
    public void MarkAsDeleted(string? deletedBy, DateTimeOffset deletedAt);
}

public static class OperationTimeContext
{
    public static DateTimeOffset? Current { get; }
    public static DateTimeOffset CurrentOrUtcNow();
    public static IDisposable BeginScope(DateTimeOffset timestamp);
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static void Reset();
}
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `createdAt` / `lastModifiedAt` / `deletedAt` / `updatedAt` | `DateTimeOffset` | UTC timestamp supplied for audit lifecycle transitions. | Should be normalized to UTC (`TimeSpan.Zero`). | Required |
| `createdBy` / `lastModifiedBy` / `deletedBy` / `updatedBy` | `string?` or `Guid` | Optional actor identifier (`Guid` overloads format via `.ToString()`). | Optional metadata tag. | `null` (`string?` overloads) |
| `timestamp` | `DateTimeOffset` | Non-default timestamp passed to `OperationTimeContext.BeginScope`. | Rejects `default(DateTimeOffset)` (`ArgumentException`); normalized via `.ToUniversalTime()`. | Required |

### 3. Returns
`OperationTimeContext.Current` returns `DateTimeOffset?`; `CurrentOrUtcNow()` returns `DateTimeOffset`; `BeginScope(...)` returns `IDisposable` (`OperationTimeScope`). Audit mutators return `void`.

### 4. Exceptions & Failure Contracts
- `ArgumentException`: Thrown by `OperationTimeContext.BeginScope(default)` ("Timestamp cannot be default(DateTimeOffset).").

### 5. Remarks
- `AuditableEntity<TId>` exposes the exact same audit properties, protected `MarkCreated`/`MarkUpdated`/`MarkDeleted` helpers, and public `Set*`/`MarkAs*` methods as `AuditableAggregateRoot<TId>` on `Entity<TId>`.
- `OperationTimeScope.Dispose()` is idempotent via `Interlocked.Exchange` and safely unwinds even out-of-order scope disposals.
- Both `IAuditableEntity`/`Auditable*` (ADR-020/ADR-023) and `OperationTimeContext` (ADR-024) have `v6.0.0` evolution plans (`TimeProvider` injection and auditing extraction).

### 6. Basic Example
```csharp
using System;
using EricksonLopez.SharedKernel;

public sealed class AuditedNote : AuditableEntity<Guid>
{
    public AuditedNote(Guid id) : base(id)
        => SetCreated(OperationTimeContext.CurrentOrUtcNow(), "system");
}
```

### 7. Advanced Example
```csharp
using System;
using EricksonLopez.SharedKernel;

public static class AuditScopeRunner
{
    public static void RunWithFrozenClock(AuditableAggregateRoot<Guid> root, Guid actorId)
    {
        using var scope = OperationTimeContext.BeginScope(new DateTimeOffset(2026, 9, 21, 12, 0, 0, TimeSpan.Zero));
        var now = OperationTimeContext.CurrentOrUtcNow();
        root.MarkAsUpdated(actorId, now);
        root.MarkAsDeleted("admin@system", now.AddMinutes(5));
    }
}
```

### 8. Best Practices
- Always dispose the `IDisposable` returned by `OperationTimeContext.BeginScope` with `using`; reserve `OperationTimeContext.Reset()` strictly for test teardown.
- Normalize all audit timestamps to UTC before calling `SetCreated`, `MarkAsUpdated`, or `MarkAsDeleted`.

### 9. Performance Profile
`OperationTimeContext.CurrentOrUtcNow()` reads `AsyncLocal<ImmutableStack<ScopeToken>?>` in `O(1)` (`0 B` when no scope is active).

### 10. Common Errors
- **Error**: Calling `OperationTimeContext.Reset()` in production request middleware wipes ambient timestamps for child async tasks. -> **Fix**: Use `using var scope = OperationTimeContext.BeginScope(utcNow);` instead.

### 11. When to Use
Use `Auditable*` when entities opt into built-in creation/modification/soft-delete fields, and `OperationTimeContext.BeginScope` for deterministic domain testing.

### 12. When NOT to Use
For new application services where `TimeProvider` can be injected explicitly, prefer `TimeProvider.GetUtcNow()` per ADR-024.

---

## `EricksonLopez.SharedKernel.Persistence` (`TableAttribute`, `ColumnAttribute`, `AuditAttribute`, `TenantScopedAttribute`, `AuditFieldType`, `EntityMetadata`, `PropertyMetadata`)

### 1. Signature
```csharp
public enum AuditFieldType { CreatedAt, CreatedBy, UpdatedAt, UpdatedBy, Version }

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
public sealed class TableAttribute : Attribute { public TableAttribute(string name); public string Name { get; } public string? Schema { get; set; } }

[AttributeUsage(AttributeTargets.Property, Inherited = false)]
public sealed class ColumnAttribute : Attribute { public ColumnAttribute(string name); public string Name { get; } public bool IsPrimaryKey { get; set; } public bool IsDatabaseGenerated { get; set; } }

[AttributeUsage(AttributeTargets.Property, Inherited = false)]
public sealed class AuditAttribute : Attribute { public AuditAttribute(AuditFieldType fieldType); public AuditFieldType FieldType { get; } }

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
public sealed class TenantScopedAttribute : Attribute { }

public sealed record EntityMetadata
{
    public required Type ClrType { get; init; }
    public string TableName { get; init; }
    public string Schema { get; init; }
    public IReadOnlyList<PropertyMetadata> Columns { get; init; }
    public IReadOnlyList<PropertyMetadata> PrimaryKeys { get; init; }
    public PropertyMetadata? TenantColumn { get; init; }
    public PropertyMetadata? SoftDeleteColumn { get; init; }
    public PropertyMetadata? ConcurrencyToken { get; init; }
    public PropertyMetadata GetColumn(string clrName);
    public bool TryGetColumn(string clrName, out PropertyMetadata? meta);
}

public sealed record PropertyMetadata(
    string ClrName, Type ClrType, string ColumnName, string DatabaseType,
    bool IsKey, bool IsNullable, bool IsAuditColumn, bool IsSoftDeleteColumn,
    bool IsTenantColumn, bool IsConcurrencyToken,
    Func<object, object?> Getter, Action<object, object?>? Setter)
{
    public Delegate? StronglyTypedGetter { get; init; }
    public Delegate? StronglyTypedSetter { get; init; }
    public TProperty GetValue<TEntity, TProperty>(TEntity entity);
    public void SetValue<TEntity, TProperty>(TEntity entity, TProperty value);
}
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `name` | `string` | Database table or column name. | Non-empty identifier string. | Required |
| `fieldType` | `AuditFieldType` | Enum classifying audit or concurrency-version role. | Defined `AuditFieldType` enum member. | Required |
| `clrName` | `string` | CLR property name passed to `GetColumn`/`TryGetColumn`. | Must be non-null (`ArgumentNullException`). | Required |
| `entity` / `value` | `TEntity` / `TProperty` | Target entity and property value for `GetValue`/`SetValue`. | `entity` must be non-null. | Required |

### 3. Returns
`GetColumn` returns `PropertyMetadata`; `TryGetColumn` returns `bool`; `GetValue<TEntity, TProperty>` returns `TProperty`; `SetValue<TEntity, TProperty>` returns `void`.

### 4. Exceptions & Failure Contracts
- `ArgumentNullException`: Thrown by `GetColumn(clrName)` and `TryGetColumn(clrName, out meta)` when `clrName` is `null`.
- `KeyNotFoundException`: Thrown by `GetColumn(clrName)` when no column matches `clrName`.

### 5. Remarks
- `EntityMetadata.Columns` and `PrimaryKeys` snapshot incoming lists into immutable wrappers on initialization.
- `ColumnIndex` is lazily built with the thread-safe 3-argument `LazyInitializer.EnsureInitialized` overload.
- `GetValue<TEntity, TProperty>` and `SetValue<TEntity, TProperty>` use `StronglyTypedGetter`/`StronglyTypedSetter` when set to bypass boxing.

### 6. Basic Example
```csharp
using System;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.Persistence;

[Table("orders", Schema = "sales")]
[TenantScoped]
public sealed class SalesOrder : Entity<Guid>
{
    [Column("order_id", IsPrimaryKey = true)]
    public new Guid Id => base.Id;

    [Column("tenant_id")]
    public string TenantId { get; set; } = string.Empty;

    [Audit(AuditFieldType.CreatedAt)]
    [Column("created_at")]
    public DateTimeOffset CreatedAt { get; set; }

    public SalesOrder(Guid id) : base(id) { }
}
```

### 7. Advanced Example
```csharp
using System.Linq;
using EricksonLopez.SharedKernel.Persistence.Generated;

public static class MetadataReader
{
    public static string? ResolveTenantColumn(System.Type entityType)
    {
        var meta = GeneratedMetadataRegistry.GetAllRawMetadata().FirstOrDefault(m => m.ClrType == entityType);
        return meta?.TenantColumn?.ColumnName;
    }
}
```

### 8. Best Practices
- Pair `EricksonLopez.SharedKernel.Persistence` with `EricksonLopez.SharedKernel.SourceGenerators` (`OutputItemType="Analyzer"`) so `GeneratedMetadataRegistry` is populated at compile time.
- Attach `StronglyTypedGetter`/`StronglyTypedSetter` for hot-path zero-boxing access.

### 9. Performance Profile
`GetColumn` and `TryGetColumn` execute in `O(1)` via ordinal dictionary lookup (`0 B` after lazy init); `GetValue`/`SetValue` inline directly when strongly-typed delegates are present.

### 10. Common Errors
- **Error**: `KeyNotFoundException` in `GetColumn("unknown")`. -> **Fix**: Pass `nameof(MyEntity.MyProperty)` or use `TryGetColumn`.

### 11. When to Use
Use for Native AOT SQL builders, Dapper repositories, and multi-tenant/audit infrastructure requiring reflection-free schema metadata (ADR-037).

### 12. When NOT to Use
Do not use when EF Core's built-in `IModel` runtime conventions already cover all persistence metadata requirements.

---

## `EricksonLopez.SharedKernel.EntityFrameworkCore` (`DomainEventsInterceptor`, `StrongIdValueConverter<TId, TValue>`, `EntityEqualityComparer<TId>`, Extensions)

### 1. Signature
```csharp
public enum DomainEventDispatchTiming { AfterCommit = 0, BeforeCommit = 1 }

public sealed class DomainEventsInterceptor : SaveChangesInterceptor
{
    public DomainEventsInterceptor();
    public DomainEventsInterceptor(IDomainEventDispatcher? dispatcher);
    public DomainEventsInterceptor(IDomainEventDispatcher? dispatcher, DomainEventDispatchTiming timing, Action<Exception, IReadOnlyList<IDomainEvent>>? onDispatchError = null);
    public static IReadOnlyList<IDomainEvent> CollectEvents(DbContext context);
    public static void ClearEvents(DbContext context);
    public static IReadOnlyList<IDomainEvent> CollectAndDrainEvents(DbContext context);
}

public class StrongIdValueConverter<TId, TValue> : ValueConverter<TId, TValue>
    where TId : struct, IStrongId<TId, TValue>
    where TValue : notnull, IEquatable<TValue>
{
    public StrongIdValueConverter();
    public StrongIdValueConverter(ConverterMappingHints? mappingHints);
    public StrongIdValueConverter(Func<TValue, TId> factory, ConverterMappingHints? mappingHints = null);
}

public sealed class EntityEqualityComparer<TId> : IEqualityComparer<Entity<TId>> where TId : notnull, IEquatable<TId>
{
    public EntityEqualityComparer();
    public bool Equals(Entity<TId>? x, Entity<TId>? y);
    public int GetHashCode(Entity<TId> obj);
}

public static class EntityEqualityComparer
{
    public static EntityEqualityComparer<TId> Create<TId>() where TId : notnull, IEquatable<TId>;
    public static Type GetUnproxiedType(Type type);
}
```
*(Plus `SharedKernelEntityFrameworkServiceCollectionExtensions.AddSharedKernelDomainEventsInterceptor()` / `<TDispatcher>()` and `SharedKernelModelConfigurationExtensions.ConfigureStrongId<TId, TValue>()` / `ConfigureStrongIdsFromAssembly` / `ConfigureStrongIdsFromAssemblies` / `IgnoreDomainEvents`.)*

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `dispatcher` | `IDomainEventDispatcher?` | Optional dispatcher invoked during save interception. | When `null`, interceptor skips dispatch cleanly. | `null` |
| `timing` | `DomainEventDispatchTiming` | Controls whether dispatch occurs after or before DB commit. | `AfterCommit` or `BeforeCommit` (`BC-016`). | `DomainEventDispatchTiming.AfterCommit` |
| `onDispatchError` | `Action<Exception, IReadOnlyList<IDomainEvent>>?` | Optional post-commit error callback. | Invoked on `AfterCommit` dispatch failures. | `null` |
| `context` | `DbContext` | EF Core `DbContext` passed to static event collection helpers. | Must be non-null (`ArgumentNullException`). | Required |
| `factory` | `Func<TValue, TId>` | Strong-ID construction delegate for `StrongIdValueConverter`. | Must be non-null (`ArgumentNullException`). | Required |

### 3. Returns
`CollectEvents` and `CollectAndDrainEvents` return `IReadOnlyList<IDomainEvent>`; extension methods return `IServiceCollection`, `ModelConfigurationBuilder`, or `ModelBuilder` for chaining.

### 4. Exceptions & Failure Contracts
- `ArgumentNullException`: Thrown when `context`, `eventData`, `factory`, `services`, `configurationBuilder`, `modelBuilder`, or `type` is `null`.
- `NotSupportedException`: Thrown on synchronous `SaveChanges()` if `IDomainEventDispatcher` does not override `Dispatch` (`BC-017`).

### 5. Remarks
- `DomainEventsInterceptor` tracks per-`DbContext` entities in `ConditionalWeakTable` synchronized by `System.Threading.Lock`, preventing memory leaks across disposed contexts.
- In `BeforeCommit` mode, any exception during dispatch or DB commit restores drained events via `RequeueDomainEvents`.
- `ConfigureStrongIdsFromAssembly` and `ConfigureStrongIdsFromAssemblies` are marked `[RequiresDynamicCode]` / `[RequiresUnreferencedCode]`.

### 6. Basic Example
```csharp
using System;
using Microsoft.EntityFrameworkCore;
using EricksonLopez.DomainPrimitives;

public static class BasicEfConfig
{
    public static void Configure<TId>(ModelConfigurationBuilder builder)
        where TId : struct, IStrongId<TId, Guid>
        => builder.ConfigureStrongId<TId, Guid>();
}
```

### 7. Advanced Example
```csharp
using System;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

public static class EfDiSetup
{
    public static void Register<TDispatcher>(IServiceCollection services)
        where TDispatcher : class, IDomainEventDispatcher
    {
        services.AddSharedKernelDomainEventsInterceptor<TDispatcher>();
    }
}
```

### 8. Best Practices
- Use `await dbContext.SaveChangesAsync(ct)` with `AfterCommit` (default) for outbox/broker dispatch, or `BeforeCommit` when dispatch participates in the same transaction.
- Use `ConfigureStrongId<TId, TValue>()` rather than `ConfigureStrongIdsFromAssembly` in Native AOT deployments.

### 9. Performance Profile
`ConditionalWeakTable` + `Lock` lookup is `O(1)` per `SaveChangesAsync`; `CollectEvents` returns `Array.Empty<IDomainEvent>()` (`0 B`) when no tracked entities implement `IHasDomainEvents`.

### 10. Common Errors
- **Error**: EF Core tries to map `DomainEvents` as a navigation/column. -> **Fix**: Call `modelBuilder.IgnoreDomainEvents()` in `OnModelCreating`.

### 11. When to Use
Use whenever `AggregateRoot<TId>` entities or `IStrongId<TId, TValue>` keys are persisted with Entity Framework Core.

### 12. When NOT to Use
Do not use in pure Dapper or non-EF Core services; use `EricksonLopez.SharedKernel.Dapper` instead.

---

## `EricksonLopez.SharedKernel.Dapper` (`DapperStrongIdRegistry`, `DapperBclTypeHandlerRegistry`, `StrongIdTypeHandler<,>`, `EntityIdTypeHandler<>`, BCL Handlers)

### 1. Signature
```csharp
public static class DapperStrongIdRegistry
{
    public static void Register<TSelf, TValue>() where TSelf : struct, IStrongId<TSelf, TValue> where TValue : notnull, IEquatable<TValue>;
    [RequiresUnreferencedCode("Scans assembly types via reflection."), RequiresDynamicCode("Constructs generic TypeHandler<T> at runtime.")]
    public static void RegisterFromAssembly(Assembly assembly);
    [RequiresUnreferencedCode("Scans assembly types via reflection."), RequiresDynamicCode("Constructs generic TypeHandler<T> at runtime.")]
    public static void RegisterFromAssemblies(params Assembly[] assemblies);
    [RequiresUnreferencedCode("Scans assembly types via reflection."), RequiresDynamicCode("Constructs generic TypeHandler<T> at runtime.")]
    public static void RegisterByConvention(Assembly assembly, Func<Type, bool>? filter = null);
}

public static class DapperBclTypeHandlerRegistry
{
    public static void RegisterAll();
}

public sealed class StrongIdTypeHandler<TSelf, TValue> : SqlMapper.TypeHandler<TSelf>
    where TSelf : struct, IStrongId<TSelf, TValue> where TValue : notnull, IEquatable<TValue>;

public sealed class EntityIdTypeHandler<TId> : SqlMapper.TypeHandler<TId>
    where TId : struct, IEntityId<TId>;

public sealed class DateOnlyTypeHandler : SqlMapper.TypeHandler<DateOnly>;
public sealed class DateTimeOffsetTypeHandler : SqlMapper.TypeHandler<DateTimeOffset>;
public sealed class TimeOnlyTypeHandler : SqlMapper.TypeHandler<TimeOnly>;
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `assembly` / `assemblies` | `Assembly` / `Assembly[]` | Assembly or assemblies scanned in reflection overloads. | Must be non-null (`ArgumentNullException`); marked `[RequiresDynamicCode]` / `[RequiresUnreferencedCode]`. | Required |
| `filter` | `Func<Type, bool>?` | Optional predicate in `RegisterByConvention`. | Filters candidate types before registration. | `null` |
| `parameter` | `IDbDataParameter` | Database command parameter populated by `SetValue`. | Must be non-null (`ArgumentNullException`). | Required |
| `value` | `object` / `TSelf` / `TId` | Database column value (`Parse`) or strong ID (`SetValue`). | Rejects `null`/`DBNull` in `Parse` (`DataException`). | Required |

### 3. Returns
Registration methods return `void`; `Parse(object)` returns `TSelf`, `TId`, `DateOnly`, `DateTimeOffset`, or `TimeOnly`.

### 4. Exceptions & Failure Contracts
- `ArgumentNullException`: Thrown when `assembly`, `assemblies`, or `parameter` is `null`.
- `DataException`: Thrown by `StrongIdTypeHandler`, `DateOnlyTypeHandler`, `DateTimeOffsetTypeHandler`, and `TimeOnlyTypeHandler` on `null`/`DBNull` or incompatible types.
- `InvalidCastException`: Thrown by `EntityIdTypeHandler<TId>.Parse` on unsupported raw types.

### 5. Remarks
- `StrongIdTypeHandler<,>`, `EntityIdTypeHandler<>`, and the three BCL handlers are reflection-free; `Dapper 2.1.100`'s `SqlMapper.AddTypeHandler` requires `Dapper.AOT` or `RuntimeFeature.IsDynamicCodeSupported` under `PublishAot=true`.
- `DateTimeOffsetTypeHandler` normalizes `DateTime` (`Local`/`Unspecified`) and offset-less strings to UTC (`TimeSpan.Zero`).

### 6. Basic Example
```csharp
using System;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.SharedKernel.Dapper;

public static class DapperSetup
{
    public static void Init<TId>() where TId : struct, IStrongId<TId, Guid>
    {
        DapperStrongIdRegistry.Register<TId, Guid>();
        DapperBclTypeHandlerRegistry.RegisterAll();
    }
}
```

### 7. Advanced Example
```csharp
using System.Data;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.Dapper;

public static class EntityIdDapperHelper
{
    public static TId ReadId<TId>(object dbValue) where TId : struct, IEntityId<TId>
        => new EntityIdTypeHandler<TId>().Parse(dbValue);

    public static void WriteId<TId>(IDbDataParameter param, TId id) where TId : struct, IEntityId<TId>
        => new EntityIdTypeHandler<TId>().SetValue(param, id);
}
```

### 8. Best Practices
- Register handlers once at startup using `DapperStrongIdRegistry.Register<TSelf, TValue>()` or `[assembly: GenerateDapperStrongIdRegistrations]`.
- Always call `DapperBclTypeHandlerRegistry.RegisterAll()` when querying `DateOnly`, `TimeOnly`, or `DateTimeOffset` with Dapper.

### 9. Performance Profile
`SetValue` and `Parse` operate with `0 B` reflection overhead (`~4.2 ns`), pre-computing `_inferredDbType` statically per closed generic `StrongIdTypeHandler<TSelf, TValue>`.

### 10. Common Errors
- **Error**: `IL2026`/`IL3050` warnings on `PublishAot=true`. -> **Fix**: Replace `RegisterFromAssembly`/`RegisterByConvention` with explicit `Register<,>()` or `DapperRegistrationGenerator`.

### 11. When to Use
Use in all Dapper repositories reading or writing `IStrongId<,>`, `IEntityId<>`, `DateOnly`, `DateTimeOffset`, or `TimeOnly`.

### 12. When NOT to Use
Do not use in EF Core-only repositories; use `StrongIdValueConverter<TId, TValue>` instead.

---

## `EricksonLopez.SharedKernel.Json`, `OpenTelemetry`, `Testing`, & `SourceGenerators`

### 1. Signature
```csharp
// EricksonLopez.SharedKernel.Json
public static class SharedKernelJsonModifiers
{
    public static void IgnoreLegacyDomainEventAliases(JsonTypeInfo typeInfo);
}

[RequiresDynamicCode("Uses JsonSerializerOptions generic value deserialization."), RequiresUnreferencedCode("Calls JsonSerializer.Deserialize/Serialize on TValue.")]
public sealed class StrongIdJsonConverter<TSelf, TValue> : JsonConverter<TSelf>
    where TSelf : struct, IStrongId<TSelf, TValue>
    where TValue : notnull, IEquatable<TValue>
{
    public override TSelf Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options);
    public override void Write(Utf8JsonWriter writer, TSelf value, JsonSerializerOptions options);
    public override TSelf ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options);
    public override void WriteAsPropertyName(Utf8JsonWriter writer, TSelf value, JsonSerializerOptions options);
}

[RequiresDynamicCode("Constructs generic StrongIdJsonConverter<,> via MakeGenericType."), RequiresUnreferencedCode("Resolves underlying TValue type via reflection.")]
public sealed class StrongIdJsonConverterFactory : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert);
    public override JsonConverter? CreateConverter(Type typeToConvert, JsonSerializerOptions options);
}

// EricksonLopez.SharedKernel.OpenTelemetry
public sealed class OpenTelemetryDomainEventDispatcher : IDomainEventDispatcher
{
    public OpenTelemetryDomainEventDispatcher(IDomainEventDispatcher inner);
    public OpenTelemetryDomainEventDispatcher(IDomainEventDispatcher inner, ActivitySource? activitySource = null, Meter? meter = null);
    public ValueTask DispatchAsync(IReadOnlyList<IDomainEvent> domainEvents, CancellationToken cancellationToken = default);
    public void Dispatch(IReadOnlyList<IDomainEvent> domainEvents);
}

public static class SharedKernelInstrumentation
{
    public const string ActivitySourceName = "EricksonLopez.SharedKernel";
    public const string Version = "5.0.0";
    public static readonly ActivitySource ActivitySource;
    public static readonly Meter Meter;
    public static readonly Counter<long> DispatchedEventsCounter;
    public static readonly Histogram<double> DispatchDurationHistogram;
    public static void RecordDomainEventDispatched(string eventType, string? tenantId = null);
    public static void RecordDispatchDuration(double durationMs, int batchSize, string? tenantId = null);
}

// Microsoft.Extensions.DependencyInjection (in EricksonLopez.SharedKernel.OpenTelemetry)
public static class SharedKernelOpenTelemetryExtensions
{
    public static TracerProviderBuilder AddSharedKernelInstrumentation(this TracerProviderBuilder builder);
    public static MeterProviderBuilder AddSharedKernelInstrumentation(this MeterProviderBuilder builder);
}

// EricksonLopez.SharedKernel.Testing
public sealed class DomainEventCollector
{
    public IReadOnlyList<IDomainEvent> CollectedEvents { get; }
    public DomainEventCollector CollectFrom(IHasDomainEvents entityWithEvents);
    public DomainEventCollector CollectFrom<TId>(AggregateRoot<TId> aggregate) where TId : notnull, IEquatable<TId>;
    public IEnumerable<TEvent> OfType<TEvent>() where TEvent : IDomainEvent;
    public TEvent ExpectEvent<TEvent>(Func<TEvent, bool>? predicate = null) where TEvent : IDomainEvent;
    public void Reset();
}

public static class AggregateRootTestExtensions
{
    public static DomainEventCollector CollectEvents<TId>(this AggregateRoot<TId> aggregate) where TId : notnull, IEquatable<TId>;
    public static DomainEventCollector CollectEvents(this IHasDomainEvents entityWithEvents);
}

// EricksonLopez.SharedKernel.SourceGenerators (Roslyn netstandard2.0)
[Generator] public sealed class DapperRegistrationGenerator : IIncrementalGenerator;
[Generator(LanguageNames.CSharp)] public sealed class MetadataSourceGenerator : IIncrementalGenerator;
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `typeInfo` | `JsonTypeInfo` | Mutable `JsonTypeInfo` passed to `IgnoreLegacyDomainEventAliases`. | Must be non-null (`ArgumentNullException`). | Required |
| `inner` | `IDomainEventDispatcher` | Inner dispatcher wrapped by `OpenTelemetryDomainEventDispatcher`. | Must be non-null (`ArgumentNullException`). | Required |
| `builder` | `TracerProviderBuilder` / `MeterProviderBuilder` | OpenTelemetry SDK builder configured by `SharedKernelOpenTelemetryExtensions.AddSharedKernelInstrumentation`. | Must be non-null (`ArgumentNullException`). | Required |
| `eventType` / `tenantId` | `string` / `string?` | Event CLR name and optional multi-tenant identifier. | `eventType` must be non-null (`ArgumentNullException`). | `null` (`tenantId`) |
| `aggregate` / `entityWithEvents` | `AggregateRoot<TId>` / `IHasDomainEvents` | Source drained into `DomainEventCollector`. | Must be non-null (`ArgumentNullException`). | Required |
| `predicate` | `Func<TEvent, bool>?` | Assertion filter in `ExpectEvent<TEvent>`. | Returns first matching event or throws `InvalidOperationException`. | `null` |

### 3. Returns
`OpenTelemetryDomainEventDispatcher.DispatchAsync` returns `ValueTask`; `DomainEventCollector.CollectFrom` returns `DomainEventCollector`; `ExpectEvent<TEvent>` returns `TEvent`; `CollectEvents` returns `DomainEventCollector`.

### 4. Exceptions & Failure Contracts
- `ArgumentNullException`: Thrown on null `typeInfo`, `inner`, `eventType`, `domainEvents`, `aggregate`, or `entityWithEvents`.
- `ArgumentException`: Thrown by `OpenTelemetryDomainEventDispatcher` when `domainEvents` contains a `null` item.
- `JsonException`: Thrown by `StrongIdJsonConverter<,>` on `null` tokens or invalid primitive values.
- `InvalidOperationException`: Thrown by `DomainEventCollector.ExpectEvent<TEvent>` when no matching event is recorded, or by `StrongIdJsonConverterFactory.CreateConverter` for non-`IStrongId` types.

### 5. Remarks
- `StrongIdJsonConverterFactory` caches up to `1024` converters in a `ConcurrentDictionary`.
- `OpenTelemetryDomainEventDispatcher` preserves and restores `Activity.Current` in `finally`.
- `DapperRegistrationGenerator` emits `RegisterAllGeneratedStrongIds()` when `[assembly: GenerateDapperStrongIdRegistrations]` is present; `MetadataSourceGenerator` emits `GeneratedMetadataRegistry.GetAllRawMetadata()`.

### 6. Basic Example
```csharp
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.Testing;

public static class BasicCollectorExample
{
    public static TEvent AssertSingle<TEvent>(IHasDomainEvents entity)
        where TEvent : EricksonLopez.Events.Contracts.IDomainEvent
        => entity.CollectEvents().ExpectEvent<TEvent>();
}
```

### 7. Advanced Example
```csharp
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using EricksonLopez.SharedKernel.Json;

public static class AotModifierConfig
{
    public static JsonSerializerOptions CreateOptions(IJsonTypeInfoResolver context)
        => new() { TypeInfoResolver = context.WithAddedModifier(SharedKernelJsonModifiers.IgnoreLegacyDomainEventAliases) };
}
```

### 8. Best Practices
- Use `SharedKernelJsonModifiers.IgnoreLegacyDomainEventAliases` via `WithAddedModifier(...)` on source-generated `JsonSerializerContext` for Native AOT.
- Register both `TracerProviderBuilder.AddSharedKernelInstrumentation()` and `MeterProviderBuilder.AddSharedKernelInstrumentation()`.

### 9. Performance Profile
`OpenTelemetryDomainEventDispatcher` short-circuits span creation via `_activitySource.HasListeners()` and skips duration timing when histograms are disabled; `DomainEventCollector.CollectedEvents` copies `_collectedEvents.ToArray()` for snapshot isolation (`BC-020`).

### 10. Common Errors
- **Error**: `StrongIdJsonConverterFactory` triggers `IL2026`/`IL3050` in Native AOT. -> **Fix**: Include your strong-ID types in `[JsonSerializable(typeof(MyId))]` on a `JsonSerializerContext` instead.

### 11. When to Use
Use `SharedKernelJsonModifiers` and Source Generators for AOT production paths, `OpenTelemetry` for distributed observability, and `DomainEventCollector` in unit tests.

### 12. When NOT to Use
Do not use `StrongIdJsonConverterFactory` in `PublishAot=true` binaries or `DomainEventCollector` in production code (it is a single-threaded test double).

---

## `Microsoft.Extensions.DependencyInjection.SharedKernelOpenTelemetryExtensions`

### 1. Signature
```csharp
namespace Microsoft.Extensions.DependencyInjection;

public static class SharedKernelOpenTelemetryExtensions
{
    public static TracerProviderBuilder AddSharedKernelInstrumentation(this TracerProviderBuilder builder);
    public static MeterProviderBuilder AddSharedKernelInstrumentation(this MeterProviderBuilder builder);
}
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `builder` | `TracerProviderBuilder` / `MeterProviderBuilder` | OpenTelemetry SDK tracer or meter provider builder. | Must be non-null (`ArgumentNullException`). | Required |

### 3. Returns
The same `TracerProviderBuilder` or `MeterProviderBuilder` with `SharedKernelInstrumentation.ActivitySourceName` (`"EricksonLopez.SharedKernel"`) registered.

### 4. Exceptions & Failure Contracts
- `ArgumentNullException`: Thrown when `builder` is `null`.

### 5. Remarks
Ships in `EricksonLopez.SharedKernel.OpenTelemetry` (`IsAotCompatible=true`) and wires both `ActivitySource` tracing and `Meter` instrumentation with zero reflection.
