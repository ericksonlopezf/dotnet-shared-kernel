# Public API Surface — EricksonLopez.SharedKernel.*

> **Source of truth**: Derived directly from compiled `src/` assemblies at version `5.0.0` (`EricksonLopez.SharedKernel.slnx` — 8 packable source projects).

---

## Table of Contents

1. [Package Overview](#package-overview)
2. [EricksonLopez.SharedKernel](#package-1-ericksonlopezsharedkernel)
3. [EricksonLopez.SharedKernel.Persistence](#package-2-ericksonlopezsharedkernelpersistence)
4. [EricksonLopez.SharedKernel.SourceGenerators](#package-3-ericksonlopezsharedkernelsourcegenerators)
5. [EricksonLopez.SharedKernel.Dapper](#package-4-ericksonlopezsharedkerneldapper)
6. [EricksonLopez.SharedKernel.EntityFrameworkCore](#package-5-ericksonlopezsharedkernelentityframeworkcore)
7. [EricksonLopez.SharedKernel.Json](#package-6-ericksonlopezsharedkerneljson)
8. [EricksonLopez.SharedKernel.OpenTelemetry](#package-7-ericksonlopezsharedkernelopentelemetry)
9. [EricksonLopez.SharedKernel.Testing](#package-8-ericksonlopezsharedkerneltesting)
10. [External Contracts Reference (`IStrongId<TSelf, TValue>`)](#external-contracts-reference)
11. [AOT and Trimming Compatibility Matrix](#aot-and-trimming-compatibility-matrix)

---

## Package Overview

| Package | Primary Namespace(s) | Version | Target Framework | AOT Safe |
|---|---|---|---|---|
| `EricksonLopez.SharedKernel` | `EricksonLopez.SharedKernel` | `5.0.0` | `net10.0` | Yes |
| `EricksonLopez.SharedKernel.Persistence` | `EricksonLopez.SharedKernel.Persistence` | `5.0.0` | `net10.0` | Yes |
| `EricksonLopez.SharedKernel.SourceGenerators` | `EricksonLopez.SharedKernel.SourceGenerators` | `5.0.0` | `netstandard2.0` | N/A (compile-time) |
| `EricksonLopez.SharedKernel.Dapper` | `EricksonLopez.SharedKernel.Dapper` | `5.0.0` | `net10.0` | Partial |
| `EricksonLopez.SharedKernel.EntityFrameworkCore` | `EricksonLopez.SharedKernel.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore`, `Microsoft.Extensions.DependencyInjection` | `5.0.0` | `net10.0` | Partial |
| `EricksonLopez.SharedKernel.Json` | `EricksonLopez.SharedKernel.Json` | `5.0.0` | `net10.0` | Yes (`SharedKernelJsonModifiers` AOT-safe; `StrongIdJsonConverter*` gated `[RequiresDynamicCode]`/`[RequiresUnreferencedCode]`) |
| `EricksonLopez.SharedKernel.OpenTelemetry` | `EricksonLopez.SharedKernel.OpenTelemetry`, `Microsoft.Extensions.DependencyInjection` | `5.0.0` | `net10.0` | Yes |
| `EricksonLopez.SharedKernel.Testing` | `EricksonLopez.SharedKernel.Testing` | `5.0.0` | `net10.0` | Yes |

---

## Package 1: `EricksonLopez.SharedKernel`

**Namespace:** `EricksonLopez.SharedKernel`  
**Dependencies:** `EricksonLopez.Events.Contracts` (`3.0.0`, zero third-party runtime dependencies)  
**AOT / Trimming:** `IsAotCompatible=true`, `IsTrimmable=true`

This is the **Tier-0 core** package. Note that `IStrongId<TSelf, TValue>` and `ValueObject` are **not** defined in this assembly — they live in `EricksonLopez.DomainPrimitives.Abstractions` (`4.0.0`), which is referenced by the `.Dapper`, `.EntityFrameworkCore`, and `.Json` integration packages.

### `IEntity`

```csharp
public interface IEntity;
```

Non-generic marker contract for domain entities.

> **v6.0.0 Evolution Notice:** `IEntity` is slated for removal evaluation in `v6.0.0` per [ADR-027](adr/adr-027-rejection-of-generic-entity-interface.md).

---

### `IEntity<TId>`

```csharp
public interface IEntity<TId> : IEntity
    where TId : notnull, IEquatable<TId>
```

Core contract for domain entities with a generic identifier.

| Member | Type | Description |
|---|---|---|
| `Id` | `TId { get; }` | The unique identifier of this entity |

---

### `IEntityId`

```csharp
public interface IEntityId
```

Non-generic contract for `Guid`-backed strongly-typed domain entity identifiers.

| Member | Type | Description |
|---|---|---|
| `Value` | `Guid { get; }` | Underlying `Guid` value of the identifier |
| `IsEmpty` | `bool` (DIM) | Returns `Value == Guid.Empty` |
| `IsDefault` | `bool` (DIM) | Returns `Value == Guid.Empty` |

---

### `IEntityId<TSelf>`

```csharp
public interface IEntityId<TSelf> : IEntityId, IParsable<TSelf>, IEquatable<TSelf>
    where TSelf : struct, IEntityId<TSelf>
```

Generic contract for `Guid`-backed strongly-typed domain entity identifiers supporting zero-reflection instantiation.

| Member | Signature | Description |
|---|---|---|
| `Create(Guid value)` | `static abstract TSelf` | Factory method creating an instance of `TSelf` from `value` |

**Usage:**
```csharp
using System;
using System.Diagnostics.CodeAnalysis;
using EricksonLopez.SharedKernel;

public readonly record struct OrderId(Guid Value) : IEntityId<OrderId>
{
    public static OrderId Create(Guid value) => new(value);

    public static OrderId Parse(string s, IFormatProvider? provider)
        => new(Guid.Parse(s, provider));

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out OrderId result)
    {
        if (Guid.TryParse(s, provider, out var guid))
        {
            result = new(guid);
            return true;
        }
        result = default;
        return false;
    }
}
```

> **v6.0.0 Evolution Notice:** `IEntityId` / `IEntityId<TSelf>` (`Guid`-only in `EricksonLopez.SharedKernel`) and `IStrongId<TSelf, TValue>` (in `EricksonLopez.DomainPrimitives.Abstractions`) are slated for identity contract unification in `v6.0.0`. Note that in `v5.0.0`, `.Json` (`StrongIdJsonConverterFactory`), `.EntityFrameworkCore` (`StrongIdValueConverter<,>`), and `DapperRegistrationGenerator` target `IStrongId<TSelf, TValue>`, while `.Dapper` provides `EntityIdTypeHandler<TId>` specifically for `IEntityId<TId>`.

---

### `Entity<TId>` (abstract class)

```csharp
public abstract class Entity<TId> : IEntity<TId>, IEquatable<Entity<TId>>
    where TId : notnull, IEquatable<TId>
```

Abstract domain entity base class. Equality is defined by exact runtime type (`GetType()`) and non-default `Id`.

| Member | Signature | Description |
|---|---|---|
| `Id` | `public TId Id { get; protected init; }` | Unique identifier. Set via `base(id)` or subclass `init` |
| `Entity()` | `protected Entity()` | Parameterless constructor for ORMs/frameworks; initializes `Id = default!` |
| `Entity(TId id)` | `protected Entity(TId id)` | Validates non-default `id`; for `string`, rejects whitespace (`string.IsNullOrWhiteSpace`) and `'\0'` (`BC-019`) |
| `Equals(Entity<TId>? other)` | `public virtual bool` | Exact runtime type match + `Id` equality; rejects `default(TId)`, `IEntityId.IsEmpty`, and whitespace `string` |
| `Equals(object? obj)` | `public override bool` | Delegates to `Equals(Entity<TId>?)` |
| `GetHashCode()` | `public override int` | `HashCode.Combine(GetType(), Id)` |
| `operator ==` | `public static bool` | Semantic equality between two entities |
| `operator !=` | `public static bool` | Semantic inequality between two entities |

> **v6.0.0 Evolution Notice:** `protected Entity()` and `protected init` on `Id` are scheduled for tightening in `v6.0.0` per [ADR-013](adr/adr-013-entity-id-initialization.md). Prefer `protected Entity(TId id)` in all domain code.

---

### `IHasDomainEvents`

```csharp
public interface IHasDomainEvents
```

Non-generic contract for domain objects that record, inspect, drain, and restore domain events.

| Member | Signature | Description |
|---|---|---|
| `DomainEvents` | `IReadOnlyList<IDomainEvent> { get; }` | Read-only view of pending domain events without clearing them |
| `ClearDomainEvents()` | `void ClearDomainEvents()` (DIM) | Clears pending events (default calls `DrainDomainEvents()`) |
| `DrainDomainEvents()` | `IReadOnlyList<IDomainEvent>` | Atomically transfers and clears all pending domain events |
| `RequeueDomainEvents(IEnumerable<IDomainEvent> events)` | `void RequeueDomainEvents(...)` (DIM) | Restores drained events on rollback; default throws `NotSupportedException` (`BC-022`) |

---

### `IAggregateRoot`

```csharp
public interface IAggregateRoot : IHasDomainEvents;
```

Marker interface representing an Aggregate Root consistency boundary in DDD.

---

### `AggregateRoot<TId>` (abstract class)

```csharp
public abstract class AggregateRoot<TId> : Entity<TId>, IAggregateRoot
    where TId : notnull, IEquatable<TId>
```

Aggregate root base class with lazy domain event buffering (`_domainEvents` remains `null` until the first `RaiseDomainEvent` call).

| Member | Signature | Description |
|---|---|---|
| `AggregateRoot()` | `protected AggregateRoot()` | Parameterless constructor for ORMs/initializers |
| `AggregateRoot(TId id)` | `protected AggregateRoot(TId id) : base(id)` | Initializes the aggregate root with the specified identifier |
| `DomainEvents` | `public IReadOnlyList<IDomainEvent>` | Cached immutable snapshot of pending events without clearing |
| `PendingDomainEventsCount` | `public int` | Zero-allocation count of pending events (`_domainEvents?.Count ?? 0`) |
| `RaiseDomainEvent(IDomainEvent)` | `protected void` | Appends a domain event (single-threaded boundary); throws `ArgumentNullException` if null |
| `ClearDomainEvents()` | `public void` | Clears pending events and cached snapshot |
| `DrainDomainEvents()` | `public IReadOnlyList<IDomainEvent>` | Atomically detaches the buffer via `Interlocked.Exchange` and returns an immutable snapshot (`0 B` when empty) |
| `RequeueDomainEvents(IEnumerable<IDomainEvent>)` | `public void` | Validates non-null/non-duplicate `EventId`s and prepends restored events before newly raised ones |

---

### `DomainEvent` (abstract record)

```csharp
public abstract record DomainEvent : IDomainEvent
```

Abstract record implementing `EricksonLopez.Events.Contracts.IDomainEvent`.

| Member | Signature / Type | Description |
|---|---|---|
| `Id` | `public EventId Id { get; }` | Time-ordered UUIDv7 identifier (`EricksonLopez.Events.Identifiers.EventId`) |
| `OccurredAt` | `public DateTimeOffset OccurredAt { get; }` | UTC occurrence timestamp (`Offset == TimeSpan.Zero`) |
| `EventId` | `public Guid EventId => Id.Value;` | Backward-compatibility alias returning `Id.Value` |
| `OccurredOn` | `public DateTimeOffset OccurredOn => OccurredAt;` | Backward-compatibility alias for `OccurredAt` |
| `DomainEvent()` | `protected DomainEvent()` | Assigns `EventId.New()` and `OperationTimeContext.CurrentOrUtcNow()` |
| `DomainEvent(EventId id, DateTimeOffset occurredAt)` | `protected DomainEvent(EventId, DateTimeOffset)` | Explicit constructor; rejects empty `id`, `default` timestamp, or `occurredAt.Offset != TimeSpan.Zero` (`BC-018`) |
| `DomainEvent(Guid eventId, DateTimeOffset occurredOn)` | `protected DomainEvent(Guid, DateTimeOffset)` | Rehydration constructor; rejects `Guid.Empty`, `default`, or non-UTC offset (`BC-018`) |

**Usage:**
```csharp
public sealed record OrderPlacedEvent(OrderId OrderId, decimal Amount) : DomainEvent;
```

---

### `DomainEventIdentityEqualityComparer` (sealed class)

```csharp
public sealed class DomainEventIdentityEqualityComparer
    : IEqualityComparer<IDomainEvent>, IEqualityComparer<DomainEvent>
```

Equality comparer comparing domain events strictly by their `Id` (`EventId`).

| Member | Signature | Description |
|---|---|---|
| `Instance` | `public static DomainEventIdentityEqualityComparer` | Singleton instance |
| `Equals(IDomainEvent?, IDomainEvent?)` | `public bool` | Compares `x.Id.Equals(y.Id)` |
| `GetHashCode(IDomainEvent)` | `public int` | Returns `obj.Id.GetHashCode()` |
| `Equals(DomainEvent?, DomainEvent?)` | `public bool` | Delegates to `IDomainEvent` overload |
| `GetHashCode(DomainEvent)` | `public int` | Delegates to `IDomainEvent` overload |

---

### `IDomainEventDispatcher`

```csharp
public interface IDomainEventDispatcher
```

Port contract for dispatching drained domain events.

| Member | Signature | Description |
|---|---|---|
| `DispatchAsync` | `ValueTask DispatchAsync(IReadOnlyList<IDomainEvent> domainEvents, CancellationToken cancellationToken = default)` | Dispatches a batch of domain events asynchronously |
| `Dispatch` | `void Dispatch(IReadOnlyList<IDomainEvent> domainEvents)` (DIM) | Synchronous dispatch; default throws `NotSupportedException` to prevent sync-over-async deadlocks (`BC-017`, `ADR-031`) |

---

### `OperationTimeContext` (static class)

```csharp
public static class OperationTimeContext
```

Ambient `AsyncLocal` deterministic UTC timestamp scope for domain logic and `DomainEvent()`.

| Member | Signature | Description |
|---|---|---|
| `Current` | `public static DateTimeOffset?` | Active ambient timestamp, or `null` if no scope is active |
| `CurrentOrUtcNow()` | `public static DateTimeOffset` | Returns `Current ?? TimeProvider.System.GetUtcNow()` |
| `BeginScope(DateTimeOffset timestamp)` | `public static IDisposable` | Pushes a UTC-normalized timestamp onto the ambient stack; rejects `default` |
| `Reset()` | `[EditorBrowsable(EditorBrowsableState.Never)] public static void` | Test-only helper clearing the ambient stack for the current async context |

> **v6.0.0 Evolution Notice:** Ambient `OperationTimeContext` is scheduled for retirement in `v6.0.0` in favor of explicit `System.TimeProvider` injection per [ADR-024](adr/adr-024-rejection-of-clock-abstraction.md).

---

### `IAuditableEntity`, `AuditableEntity<TId>`, `AuditableAggregateRoot<TId>`

- `public interface IAuditableEntity` exposes `DateTimeOffset CreatedAt`, `string? CreatedBy`, `DateTimeOffset? LastModifiedAt`, and `string? LastModifiedBy`.
- `public abstract class AuditableEntity<TId> : Entity<TId>, IAuditableEntity` and `public abstract class AuditableAggregateRoot<TId> : AggregateRoot<TId>, IAuditableEntity` expose:
  - **Properties:** `CreatedAt`, `CreatedBy`, `LastModifiedAt`, `LastModifiedBy`, `UpdatedAt` (alias), `UpdatedBy` (alias), `DeletedAt`, `DeletedBy`, `IsDeleted`
  - **Constructors:** parameterless, `(TId id)`, `(TId id, Guid createdBy, DateTimeOffset createdAt)`, `(TId id, DateTimeOffset createdAt, string? createdBy = null, DateTimeOffset? lastModifiedAt = null, string? lastModifiedBy = null)`
  - **Mutators:** `SetCreated`, `SetModified`, `SetDeleted`, `protected MarkCreated` (2 overloads), `protected MarkUpdated` (2 overloads), `protected MarkDeleted` (2 overloads), `MarkAsUpdated` (2 overloads), `MarkAsDeleted` (2 overloads)

> **v6.0.0 Evolution Notice:** `IAuditableEntity`, `AuditableEntity<TId>`, and `AuditableAggregateRoot<TId>` are scheduled for extraction/removal in `v6.0.0` per [ADR-020](adr/adr-020-rejection-of-auditing-fields.md), [ADR-023](adr/adr-023-rejection-of-soft-delete.md), and [ADR-037](adr/adr-037-persistence-metadata-architecture.md). Prefer composition via `EricksonLopez.SharedKernel.Persistence` attributes (`[Audit]`, `[Column]`) for new entities.

---

## Package 2: `EricksonLopez.SharedKernel.Persistence`

**Namespace:** `EricksonLopez.SharedKernel.Persistence`  
**Dependencies:** `EricksonLopez.SharedKernel`  
**AOT / Trimming:** `IsAotCompatible=true`, `IsTrimmable=true`

Compile-time schema, audit, and tenant metadata descriptors per [ADR-037](adr/adr-037-persistence-metadata-architecture.md).

### Attributes & Enum

| Type | Kind | Members |
|---|---|---|
| `TableAttribute` | `public sealed class : Attribute` | `TableAttribute(string name)`, `string Name { get; }`, `string? Schema { get; set; }` |
| `ColumnAttribute` | `public sealed class : Attribute` | `ColumnAttribute(string name)`, `string Name { get; }`, `bool IsPrimaryKey { get; set; }`, `bool IsDatabaseGenerated { get; set; }` |
| `AuditAttribute` | `public sealed class : Attribute` | `AuditAttribute(AuditFieldType fieldType)`, `AuditFieldType FieldType { get; }` |
| `AuditFieldType` | `public enum` | `CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy`, `Version` |
| `TenantScopedAttribute` | `public sealed class : Attribute` | Parameterless constructor; marks an entity as tenant-isolated |

### `EntityMetadata` (sealed record)

| Member | Type / Signature | Description |
|---|---|---|
| `ClrType` | `public required Type ClrType { get; init; }` | CLR entity type |
| `TableName` | `public string TableName { get; init; }` | Target database table name (default `string.Empty`) |
| `Schema` | `public string Schema { get; init; }` | Database schema name (default `"public"`) |
| `Columns` | `public IReadOnlyList<PropertyMetadata> Columns { get; init; }` | Mapped columns |
| `PrimaryKeys` | `public IReadOnlyList<PropertyMetadata> PrimaryKeys { get; init; }` | Primary key columns |
| `TenantColumn` | `public PropertyMetadata? TenantColumn { get; init; }` | Tenant column metadata, or `null` |
| `SoftDeleteColumn` | `public PropertyMetadata? SoftDeleteColumn { get; init; }` | Soft-delete column metadata, or `null` |
| `ConcurrencyToken` | `public PropertyMetadata? ConcurrencyToken { get; init; }` | Concurrency token metadata, or `null` |
| `GetColumn(string clrName)` | `public PropertyMetadata` | Looks up column by CLR property name (`StringComparer.Ordinal`); throws `KeyNotFoundException` if missing |
| `TryGetColumn(string clrName, out PropertyMetadata? meta)` | `public bool` | Non-throwing ordinal lookup |

### `PropertyMetadata` (sealed record)

Positional constructor:
```csharp
public sealed record PropertyMetadata(
    string ClrName,
    Type ClrType,
    string ColumnName,
    string DatabaseType,
    bool IsKey,
    bool IsNullable,
    bool IsAuditColumn,
    bool IsSoftDeleteColumn,
    bool IsTenantColumn,
    bool IsConcurrencyToken,
    Func<object, object?> Getter,
    Action<object, object?>? Setter)
```

Additional members:
- `public Delegate? StronglyTypedGetter { get; init; }`
- `public Delegate? StronglyTypedSetter { get; init; }`
- `public TProperty GetValue<TEntity, TProperty>(TEntity entity)`
- `public void SetValue<TEntity, TProperty>(TEntity entity, TProperty value)`

---

## Package 3: `EricksonLopez.SharedKernel.SourceGenerators`

**Namespace:** `EricksonLopez.SharedKernel.SourceGenerators`  
**Type:** Roslyn Incremental Source Generator (`netstandard2.0`, `DevelopmentDependency=true`)  
**Dependencies:** `Microsoft.CodeAnalysis.CSharp` (`5.9.0`), `Microsoft.CodeAnalysis.Analyzers` (`5.9.0`) (`PrivateAssets=all`)

*(Note: `StrongIdGenerator` was deleted in `v4.0.0` per `BC-012`.)*

### `DapperRegistrationGenerator` (`[Generator]`, sealed class)

Implements `IIncrementalGenerator`.

- **Post-initialization output:** Emits `internal sealed class GenerateDapperStrongIdRegistrationsAttribute` in namespace `EricksonLopez.SharedKernel.Dapper`.
- **Trigger:** `[assembly: GenerateDapperStrongIdRegistrations]` or `[GenerateDapperStrongIdRegistrations]` on a type.
- **Discovery:** Scans concrete types implementing `IStrongId<TSelf, TValue>` or decorated with `[StrongId(typeof(T))]` / `[StrongId<T>]`.
- **Emitted API (`GeneratedDapperStrongIdRegistryExtensions.g.cs`):**
  ```csharp
  namespace EricksonLopez.SharedKernel.Dapper
  {
      public static class GeneratedDapperStrongIdRegistryExtensions
      {
          public static void RegisterAllGeneratedStrongIds() { /* ... */ }
      }
  }
  ```

### `MetadataSourceGenerator` (`[Generator(LanguageNames.CSharp)]`, sealed class)

Implements `IIncrementalGenerator`.

- **Trigger:** Compilation references `EricksonLopez.SharedKernel.Persistence` (`EntityMetadata`) and defines concrete classes deriving from `Entity<TId>`, `AggregateRoot<TId>`, or implementing `IEntity`/`IAggregateRoot`.
- **Emitted API (`GeneratedMetadataRegistry.g.cs`):**
  ```csharp
  namespace EricksonLopez.SharedKernel.Persistence.Generated;

  public static class GeneratedMetadataRegistry
  {
      public static IEnumerable<EntityMetadata> GetAllRawMetadata() { /* ... */ }
  }
  ```

---

## Package 4: `EricksonLopez.SharedKernel.Dapper`

**Namespace:** `EricksonLopez.SharedKernel.Dapper`  
**Dependencies:** `EricksonLopez.SharedKernel`, `Dapper`, `EricksonLopez.DomainPrimitives.Abstractions`

### `DapperStrongIdRegistry` (static class)

| Method | AOT Safe | Description |
|---|---|---|
| `Register<TSelf, TValue>()` | Yes | Explicit zero-reflection registration for `IStrongId<TSelf, TValue>` |
| `RegisterFromAssembly(Assembly assembly)` | No (`IL2026`, `IL3050`) | Scans an assembly and registers handlers for `IStrongId<,>` types |
| `RegisterFromAssemblies(params Assembly[] assemblies)` | No (`IL2026`, `IL3050`) | Multi-assembly overload |
| `RegisterByConvention(Assembly assembly, Func<Type, bool>? filter = null)` | No (`IL2026`, `IL3050`) | Registers `IStrongId<,>` types or value types matching the `*Id` / `Value` + single-parameter constructor convention |

### `DapperBclTypeHandlerRegistry` (static class)

| Method | AOT Safe | Description |
|---|---|---|
| `RegisterAll()` | Yes | Registers `DateOnlyTypeHandler`, `DateTimeOffsetTypeHandler`, and `TimeOnlyTypeHandler` with `SqlMapper` |

### `EntityIdTypeHandler<TId>` (sealed class)

```csharp
public sealed class EntityIdTypeHandler<TId> : SqlMapper.TypeHandler<TId>
    where TId : struct, IEntityId<TId>
```

Zero-reflection `Guid`-backed Dapper type handler for `IEntityId<TId>` (`SetValue` sets `DbType.Guid`; `Parse` accepts `Guid`, `string`, or 16-byte `byte[]`, throwing `InvalidCastException` otherwise). Register explicitly via `SqlMapper.AddTypeHandler(new EntityIdTypeHandler<OrderId>())`.

### `StrongIdTypeHandler<TSelf, TValue>` (sealed class)

```csharp
public sealed class StrongIdTypeHandler<TSelf, TValue> : SqlMapper.TypeHandler<TSelf>
    where TSelf : struct, IStrongId<TSelf, TValue>
    where TValue : notnull, IEquatable<TValue>
```

Maps between `IStrongId<TSelf, TValue>` and database parameters; throws `DataException` on null/incompatible values or validation failure.

### BCL Date/Time Type Handlers

- `public sealed class DateOnlyTypeHandler : SqlMapper.TypeHandler<DateOnly>`
- `public sealed class DateTimeOffsetTypeHandler : SqlMapper.TypeHandler<DateTimeOffset>` (normalizes `DateTime` and offset-less strings as UTC while preserving explicit `DateTimeOffset` offsets)
- `public sealed class TimeOnlyTypeHandler : SqlMapper.TypeHandler<TimeOnly>`

---

## Package 5: `EricksonLopez.SharedKernel.EntityFrameworkCore`

**Namespace:** `EricksonLopez.SharedKernel.EntityFrameworkCore`  
**Extension Method Namespaces:** `Microsoft.EntityFrameworkCore`, `Microsoft.Extensions.DependencyInjection`  
**Dependencies:** `EricksonLopez.SharedKernel`, `EricksonLopez.DomainPrimitives.Abstractions`, `Microsoft.EntityFrameworkCore`, `Microsoft.Extensions.DependencyInjection.Abstractions`

### `DomainEventDispatchTiming` (enum)

| Value | Description |
|---|---|
| `AfterCommit = 0` | Default. Dispatches drained events in `SavedChanges` / `SavedChangesAsync` after database commit |
| `BeforeCommit = 1` | Drains and dispatches in `SavingChanges` / `SavingChangesAsync`; restores events via `RequeueDomainEvents` on failure |

### `DomainEventsInterceptor` (sealed class : `SaveChangesInterceptor`)

| Member | Signature | Description |
|---|---|---|
| `DomainEventsInterceptor()` | `public DomainEventsInterceptor()` | No dispatcher; `AfterCommit` timing |
| `DomainEventsInterceptor(IDomainEventDispatcher?)` | `public DomainEventsInterceptor(IDomainEventDispatcher? dispatcher)` | `AfterCommit` timing |
| `DomainEventsInterceptor(IDomainEventDispatcher?, DomainEventDispatchTiming, Action<Exception, IReadOnlyList<IDomainEvent>>? = null)` | `public DomainEventsInterceptor(...)` | Full configuration including post-commit error callback |
| `SavingChanges` / `SavingChangesAsync` | `override` | In `BeforeCommit`, drains and dispatches (`Dispatch` sync / `DispatchAsync` async); in `AfterCommit`, tracks entities |
| `SavedChanges` / `SavedChangesAsync` | `override` | In `AfterCommit`, drains and dispatches (`Dispatch` sync / `DispatchAsync` async) |
| `SaveChangesFailed` / `SaveChangesFailedAsync` | `override` | Restores `BeforeCommit` drained events via `RequeueDomainEvents` and cleans tracking state |
| `CollectEvents(DbContext)` | `public static IReadOnlyList<IDomainEvent>` | Non-destructive read of pending events across tracked `IHasDomainEvents` entities |
| `ClearEvents(DbContext)` | `public static void` | Clears pending events across tracked `IHasDomainEvents` entities |
| `CollectAndDrainEvents(DbContext)` | `public static IReadOnlyList<IDomainEvent>` | Drains pending events across tracked `IHasDomainEvents` entities |

> **Synchronous `SaveChanges()` Note ([ADR-031](adr/adr-031-sync-dispatcher-policy.md)):** Synchronous `SavingChanges` and `SavedChanges` invoke `IDomainEventDispatcher.Dispatch(...)` rather than blocking on `DispatchAsync`. Dispatchers that only implement `DispatchAsync` will throw `NotSupportedException` under synchronous `SaveChanges()`.

### `EntityEqualityComparer<TId>` (sealed class) & `EntityEqualityComparer` (static class)

- `public sealed class EntityEqualityComparer<TId> : IEqualityComparer<Entity<TId>> where TId : notnull, IEquatable<TId>`
- `public static class EntityEqualityComparer` with `Create<TId>()` and `GetUnproxiedType(Type type)` (unwraps Castle DynamicProxy / `*Proxy` types per [ADR-015](adr/adr-015-rejection-of-proxy-unboxing.md)).

### `StrongIdValueConverter<TId, TValue>` (class)

```csharp
public class StrongIdValueConverter<TId, TValue> : ValueConverter<TId, TValue>
    where TId : struct, IStrongId<TId, TValue>
    where TValue : notnull, IEquatable<TValue>
```

*(Note: `StrongIdValueConverter<TId, TValue>` remains unsealed in `v5.0.0` for binary compatibility with the `v3.0.0` baseline; sealing is scheduled for `v6.0.0`.)*

Constructors:
- `public StrongIdValueConverter()`
- `public StrongIdValueConverter(ConverterMappingHints? mappingHints)`
- `public StrongIdValueConverter(Func<TValue, TId> factory, ConverterMappingHints? mappingHints = null)`

### `SharedKernelModelConfigurationExtensions` (`Microsoft.EntityFrameworkCore`)

| Method | AOT Safe | Description |
|---|---|---|
| `ConfigureStrongId<TId, TValue>(this ModelConfigurationBuilder)` | Yes | Configures `StrongIdValueConverter<TId, TValue>` |
| `ConfigureStrongIdsFromAssembly(this ModelConfigurationBuilder, Assembly)` | No (`IL2026`, `IL3050`) | Scans assembly for `IStrongId<,>` types |
| `ConfigureStrongIdsFromAssemblies(this ModelConfigurationBuilder, params Assembly[])` | No (`IL2026`, `IL3050`) | Multi-assembly overload |
| `IgnoreDomainEvents(this ModelBuilder)` | Yes | Ignores `DomainEvents` and `DrainDomainEvents` on tracked `IHasDomainEvents` entity types |

### `SharedKernelEntityFrameworkServiceCollectionExtensions` (`Microsoft.Extensions.DependencyInjection`)

- `AddSharedKernelDomainEventsInterceptor(this IServiceCollection)`
- `AddSharedKernelDomainEventsInterceptor<TDispatcher>(this IServiceCollection) where TDispatcher : class, IDomainEventDispatcher`

---

## Package 6: `EricksonLopez.SharedKernel.Json`

**Namespace:** `EricksonLopez.SharedKernel.Json`  
**Dependencies:** `EricksonLopez.SharedKernel`, `EricksonLopez.DomainPrimitives.Abstractions`  
**AOT / Trimming:** `IsAotCompatible=true`, `IsTrimmable=true` (`SharedKernelJsonModifiers` is AOT-safe; `StrongIdJsonConverter*` types carry `[RequiresDynamicCode]` and `[RequiresUnreferencedCode]`)

### `SharedKernelJsonModifiers` (static class)

| Method | AOT Safe | Description |
|---|---|---|
| `IgnoreLegacyDomainEventAliases(JsonTypeInfo typeInfo)` | Yes | Strips redundant `EventId` and `OccurredOn` properties from `DomainEvent` JSON serialization contracts (compatible with `JsonSerializerContext` source generation) |

### `StrongIdJsonConverter<TSelf, TValue>` (sealed class)

Annotated `[RequiresDynamicCode]` and `[RequiresUnreferencedCode]`.

| Member | Description |
|---|---|
| `Read(ref Utf8JsonReader, Type, JsonSerializerOptions)` | Deserializes `TValue` and constructs `TSelf.Create(primitive)` |
| `Write(Utf8JsonWriter, TSelf, JsonSerializerOptions)` | Serializes `value.Value` |
| `ReadAsPropertyName(ref Utf8JsonReader, Type, JsonSerializerOptions)` | Deserializes `Dictionary<TSelf, T>` keys |
| `WriteAsPropertyName(Utf8JsonWriter, TSelf, JsonSerializerOptions)` | Serializes `Dictionary<TSelf, T>` keys |

### `StrongIdJsonConverterFactory` (sealed class)

Annotated `[RequiresDynamicCode]` and `[RequiresUnreferencedCode]`.

| Member | Description |
|---|---|
| `CanConvert(Type typeToConvert)` | Returns `true` if `typeToConvert` implements `IStrongId<,>` |
| `CreateConverter(Type typeToConvert, JsonSerializerOptions options)` | Dynamically creates and caches (up to 1024 entries) a `StrongIdJsonConverter<TSelf, TValue>` |

---

## Package 7: `EricksonLopez.SharedKernel.OpenTelemetry`

**Namespace:** `EricksonLopez.SharedKernel.OpenTelemetry`  
**Extension Method Namespace:** `Microsoft.Extensions.DependencyInjection`  
**Dependencies:** `EricksonLopez.SharedKernel`, `OpenTelemetry.Api`, `Microsoft.Extensions.DependencyInjection.Abstractions`  
**AOT / Trimming:** `IsAotCompatible=true`, `IsTrimmable=true`

### `SharedKernelInstrumentation` (static class)

| Member | Type / Signature | Value / Description |
|---|---|---|
| `ActivitySourceName` | `const string` | `"EricksonLopez.SharedKernel"` |
| `Version` | `const string` | `"5.0.0"` |
| `ActivitySource` | `public static readonly ActivitySource` | `new(ActivitySourceName, Version)` |
| `Meter` | `public static readonly Meter` | `new(ActivitySourceName, Version)` |
| `DispatchedEventsCounter` | `public static readonly Counter<long>` | `domain_events.dispatched` (`{events}`) |
| `DispatchDurationHistogram` | `public static readonly Histogram<double>` | `domain_events.dispatch_duration` (`ms`) |
| `Attributes.EventId` | `const string` | `"domain_event.id"` |
| `Attributes.EventType` | `const string` | `"domain_event.type"` |
| `Attributes.OccurredAt` | `const string` | `"domain_event.occurred_at"` |
| `Attributes.TenantId` | `const string` | `"tenant.id"` |
| `RecordDomainEventDispatched(string eventType, string? tenantId = null)` | `public static void` | Records counter increment with optional `tenant.id` tag |
| `RecordDispatchDuration(double durationMs, int batchSize, string? tenantId = null)` | `public static void` | Records duration histogram with `batch_size` and optional `tenant.id` tag |

### `OpenTelemetryDomainEventDispatcher` (sealed class : `IDomainEventDispatcher`)

- `public OpenTelemetryDomainEventDispatcher(IDomainEventDispatcher inner)`
- `public OpenTelemetryDomainEventDispatcher(IDomainEventDispatcher inner, ActivitySource? activitySource = null, Meter? meter = null)`
- `public ValueTask DispatchAsync(IReadOnlyList<IDomainEvent> domainEvents, CancellationToken cancellationToken = default)`
- `public void Dispatch(IReadOnlyList<IDomainEvent> domainEvents)`

### `SharedKernelOpenTelemetryExtensions` (`Microsoft.Extensions.DependencyInjection`)

- `AddSharedKernelInstrumentation(this TracerProviderBuilder builder)` — calls `builder.AddSource(SharedKernelInstrumentation.ActivitySourceName)`.
- `AddSharedKernelInstrumentation(this MeterProviderBuilder builder)` — calls `builder.AddMeter(SharedKernelInstrumentation.ActivitySourceName)`.

---

## Package 8: `EricksonLopez.SharedKernel.Testing`

**Namespace:** `EricksonLopez.SharedKernel.Testing`  
**Dependencies:** `EricksonLopez.SharedKernel`

### `DomainEventCollector` (sealed class)

| Member | Signature | Description |
|---|---|---|
| `CollectedEvents` | `IReadOnlyList<IDomainEvent>` | Snapshot array (`_collectedEvents.ToArray()`, `BC-020`) of collected events |
| `CollectFrom(IHasDomainEvents)` | `DomainEventCollector` | Drains and collects events from any `IHasDomainEvents` instance |
| `CollectFrom<TId>(AggregateRoot<TId>)` | `DomainEventCollector` | Drains and collects events from an `AggregateRoot<TId>` |
| `OfType<TEvent>()` | `IEnumerable<TEvent>` | Filters collected events (`where TEvent : IDomainEvent`) |
| `ExpectEvent<TEvent>(Func<TEvent, bool>? predicate = null)` | `TEvent` | Returns first match or throws `InvalidOperationException` |
| `Reset()` | `void` | Clears collected events |

### `AggregateRootTestExtensions` (static class)

- `CollectEvents<TId>(this AggregateRoot<TId> aggregate)`
- `CollectEvents(this IHasDomainEvents entityWithEvents)`

---

## External Contracts Reference

- **`EricksonLopez.Events.Contracts` (`3.0.0`)**: Referenced by `EricksonLopez.SharedKernel`. Provides `IDomainEvent`, `IEvent`, `EventId`, and event envelope/handler contracts with zero third-party dependencies.
- **`EricksonLopez.DomainPrimitives.Abstractions` (`4.0.0`)**: Referenced by `.Dapper`, `.EntityFrameworkCore`, and `.Json`. Provides `IStrongId<TSelf, TValue>` (inheriting `IDomainPrimitive<TSelf, TValue>`), `IGuidStrongId<TSelf>`, `ValueObject`, and `ValueObjectAttribute`.

---

## AOT and Trimming Compatibility Matrix

| Package | Reflection-Requiring APIs | AOT-Safe Alternatives |
|---|---|---|
| `SharedKernel` | None | All APIs are AOT-safe |
| `Persistence` | None | `EntityMetadata`, `PropertyMetadata`, and attributes are AOT-safe |
| `SourceGenerators` | N/A (compile-time) | Generates AOT-safe Dapper registrations and metadata |
| `Dapper` | `RegisterFromAssembly`, `RegisterFromAssemblies`, `RegisterByConvention` | `Register<TSelf, TValue>()`, `EntityIdTypeHandler<TId>`, `DapperBclTypeHandlerRegistry.RegisterAll()`, or `DapperRegistrationGenerator` |
| `EntityFrameworkCore` | `ConfigureStrongIdsFromAssembly`, `ConfigureStrongIdsFromAssemblies` | `ConfigureStrongId<TId, TValue>()`, `StrongIdValueConverter<TId, TValue>`, `DomainEventsInterceptor` |
| `Json` | `StrongIdJsonConverter<,>`, `StrongIdJsonConverterFactory` | `SharedKernelJsonModifiers.IgnoreLegacyDomainEventAliases` with `System.Text.Json` `JsonSerializerContext` source generation |
| `OpenTelemetry` | None | All APIs are AOT-safe |
| `Testing` | None | Test-only SDK |
