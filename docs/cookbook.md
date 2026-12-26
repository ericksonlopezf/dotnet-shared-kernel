# Enterprise Cookbook — `EricksonLopez.SharedKernel` (`v5.0.0`)

> **Architectural Layer:** Tier-0 Domain Substrate & Adapters  
> **Target Framework:** `.NET 10.0 LTS` (`net10.0`) + Roslyn `netstandard2.0`  
> **Core Invariants:** Strongly-Typed Identity, Lazy Event Buffering, Atomic Drain/Requeue, Explicit Imports (`<ImplicitUsings>disable</ImplicitUsings>`).

---

## Recipe 1: Defining Strongly-Typed Entity Identifiers (`IStrongId<TSelf, TValue>` & `IEntityId<TSelf>`)

### Problem
Passing raw `Guid`, `int`, or `string` identifiers across constructors and service boundaries causes parameter transposition bugs that compile cleanly yet corrupt domain relationships at runtime.

### Solution
Model identifiers as `readonly record struct` types implementing either `IStrongId<TSelf, TValue>` (for full `.Dapper`, `.EntityFrameworkCore`, and `.Json` integration) or `IEntityId<TSelf>` (for zero-dependency `Guid` IDs in `EricksonLopez.SharedKernel`).

### Complete Code
```csharp
using System;
using System.Diagnostics.CodeAnalysis;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;
using EricksonLopez.SharedKernel;

namespace EricksonLopez.SharedKernel.Cookbook;

public readonly record struct OrderId(Guid Value) : IStrongId<OrderId, Guid>
{
    public static string PrimitiveName => nameof(OrderId);
    public bool IsDefault => Value == Guid.Empty;
    public static OrderId Empty => new(Guid.Empty);
    public static OrderId Create() => new(Guid.CreateVersion7());
    public static OrderId Create(Guid value) => new(value);

    public static bool TryCreate(Guid value, out OrderId result, out PrimitiveError validationError)
    {
        result = new(value);
        validationError = default;
        return true;
    }
}

public readonly record struct InvoiceId(Guid Value) : IEntityId<InvoiceId>
{
    public static InvoiceId Create(Guid value) => new(value);
    public static InvoiceId Create() => new(Guid.CreateVersion7());

    public static InvoiceId Parse(string s, IFormatProvider? provider)
        => new(Guid.Parse(s, provider));

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out InvoiceId result)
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

### Explanation
1. `readonly record struct` guarantees zero heap allocation (`0 B`) and value-based structural equality.
2. `IStrongId<OrderId, Guid>` enables `StrongIdValueConverter<OrderId, Guid>`, `DapperStrongIdRegistry.Register<OrderId, Guid>()`, and `DapperRegistrationGenerator` discovery.
3. `IEntityId<InvoiceId>` implements `IEntityId`, `IParsable<InvoiceId>`, and `IEquatable<InvoiceId>` without external dependencies beyond `EricksonLopez.SharedKernel`, pairing directly with `EntityIdTypeHandler<InvoiceId>`.

### Best Practices
- Always use `Guid.CreateVersion7()` for newly generated IDs to maintain B-tree index locality in PostgreSQL and SQL Server.
- Implement `IStrongId<TSelf, TValue>` as a `readonly record struct` (class-based `IStrongId` types are rejected by the `struct` constraint introduced in `BC-023`).

### Common Pitfalls
- Passing `OrderId.Empty` (`Guid.Empty`) into `Entity<OrderId>(id)` or `AggregateRoot<OrderId>(id)` throws `ArgumentException` ("Entity identity cannot be default."). Always construct valid IDs via `Create()`.

---

## Recipe 2: Modeling Aggregate Roots with Lazy Event Buffering & Deterministic UTC Time

### Problem
Eagerly allocating `List<IDomainEvent>` inside every entity constructor creates unnecessary GC pressure on read-only query paths, while calling `DateTimeOffset.UtcNow` directly inside entities makes event timestamps non-deterministic in unit tests.

### Solution
Inherit from `AggregateRoot<TId>` (lazy buffer remains `null` until `RaiseDomainEvent` is called), derive events from `DomainEvent` (which uses `OperationTimeContext.CurrentOrUtcNow()`), and freeze time deterministically via `OperationTimeContext.BeginScope`.

### Complete Code
```csharp
using System;
using EricksonLopez.SharedKernel;

namespace EricksonLopez.SharedKernel.Cookbook;

public sealed record CustomerRegisteredEvent(CustomerId CustomerId, string Email) : DomainEvent;

public readonly record struct CustomerId(Guid Value) : IEntityId<CustomerId>
{
    public static CustomerId Create(Guid value) => new(value);
    public static CustomerId Create() => new(Guid.CreateVersion7());
    public static CustomerId Parse(string s, IFormatProvider? provider) => new(Guid.Parse(s, provider));
    public static bool TryParse(string? s, IFormatProvider? provider, out CustomerId result)
    {
        if (Guid.TryParse(s, provider, out var g)) { result = new(g); return true; }
        result = default;
        return false;
    }
}

public sealed class Customer : AggregateRoot<CustomerId>
{
    public string FullName { get; private set; }
    public string Email { get; private set; }

    private Customer(CustomerId id, string fullName, string email) : base(id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        FullName = fullName;
        Email = email;
    }

    public static Customer Register(CustomerId id, string fullName, string email)
    {
        var customer = new Customer(id, fullName, email);
        customer.RaiseDomainEvent(new CustomerRegisteredEvent(id, email));
        return customer;
    }

    public static Customer Hydrate(CustomerId id, string fullName, string email)
        => new(id, fullName, email);
}
```

### Explanation
1. `Customer.Hydrate(...)` constructs `Customer` without calling `RaiseDomainEvent`, keeping `_domainEvents` `null` (`0 B` event allocation) and `PendingDomainEventsCount == 0`.
2. `Customer.Register(...)` records `CustomerRegisteredEvent` with a UUIDv7 `Id` and UTC `OccurredAt` sourced from `OperationTimeContext.CurrentOrUtcNow()`.
3. `AggregateRoot<TId>.DrainDomainEvents()` atomically detaches the list via `Interlocked.Exchange` and returns an immutable snapshot.

### Best Practices
- Expose static business factory methods (`Register`) for state-mutating creation and separate `Hydrate` paths for persistence rehydration.
- Wrap `OperationTimeContext.BeginScope(utcTimestamp)` in a `using` block so `OperationTimeScope.Dispose()` pops the `AsyncLocal` stack deterministically.

### Common Pitfalls
- Never pass a local `DateTimeOffset` (non-zero offset) to `DomainEvent(EventId, DateTimeOffset)` or `DomainEvent(Guid, DateTimeOffset)` — `BC-018` throws `ArgumentException` when `Offset != TimeSpan.Zero`.

---

## Recipe 3: Atomic Event Draining & Rollback Restoration (`DrainDomainEvents` / `RequeueDomainEvents`)

### Problem
When dispatching domain events inside a custom Unit of Work or Outbox pipeline, transient failures after draining must not silently discard uncommitted domain events.

### Solution
Drain events atomically via `IHasDomainEvents.DrainDomainEvents()` and restore them on failure via `RequeueDomainEvents(events)`.

### Complete Code
```csharp
using System.Threading;
using System.Threading.Tasks;
using EricksonLopez.SharedKernel;

namespace EricksonLopez.SharedKernel.Cookbook;

public static class UnitOfWorkEventRelay
{
    public static async Task DispatchWithRollbackAsync(
        IHasDomainEvents aggregate,
        IDomainEventDispatcher dispatcher,
        CancellationToken cancellationToken)
    {
        var drained = aggregate.DrainDomainEvents();
        if (drained.Count == 0)
        {
            return;
        }

        try
        {
            await dispatcher.DispatchAsync(drained, cancellationToken);
        }
        catch
        {
            aggregate.RequeueDomainEvents(drained);
            throw;
        }
    }
}
```

### Explanation
1. `DrainDomainEvents()` detaches the buffer atomically so no concurrent consumer can double-drain the same events.
2. If `DispatchAsync` throws, `RequeueDomainEvents(drained)` validates against null entries and duplicate `EventId`s, then prepends the restored events ahead of any newly raised events.
3. Custom `IHasDomainEvents` implementations must override `RequeueDomainEvents`; the default interface method throws `NotSupportedException` (`BC-022`) to prevent silent loss.

### Best Practices
- Prefer `AggregateRoot<TId>` or `AuditableAggregateRoot<TId>`, which implement `DrainDomainEvents()` and `RequeueDomainEvents(...)` cleanly.
- Use `DomainEventIdentityEqualityComparer.Instance` when deduplicating restored events across retry boundaries.

### Common Pitfalls
- Calling `DomainEvents` instead of `DrainDomainEvents()` leaves events queued on the aggregate, causing duplicate dispatches on subsequent commits.

---

## Recipe 4: Entity Framework Core Integration (`DomainEventsInterceptor` & `ConfigureStrongId`)

### Problem
Persisting aggregates with strongly-typed IDs in EF Core requires value converters, ignoring `IHasDomainEvents` properties, and dispatching domain events safely relative to transaction commit without sync-over-async deadlocks.

### Solution
Register `ConfigureStrongId<TId, TValue>()` in `ConfigureConventions`, call `modelBuilder.IgnoreDomainEvents()` in `OnModelCreating`, and wire `DomainEventsInterceptor` via `AddSharedKernelDomainEventsInterceptor<TDispatcher>()`.

### Complete Code
```csharp
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using EricksonLopez.Events.Contracts;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace EricksonLopez.SharedKernel.Cookbook;

public sealed class NoOpDispatcher : IDomainEventDispatcher
{
    public ValueTask DispatchAsync(IReadOnlyList<IDomainEvent> domainEvents, CancellationToken cancellationToken = default)
        => ValueTask.CompletedTask;
}

public sealed class OrdersDbContext : DbContext
{
    public DbSet<Customer> Customers => Set<Customer>();

    public OrdersDbContext(DbContextOptions<OrdersDbContext> options) : base(options)
    {
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.ConfigureStrongId<OrderId, Guid>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.IgnoreDomainEvents();
    }

    public static ServiceProvider BuildServiceProvider()
    {
        var services = new ServiceCollection();
        services.AddSharedKernelDomainEventsInterceptor<NoOpDispatcher>();
        services.AddDbContext<OrdersDbContext>((sp, opts) =>
            opts.UseInMemoryDatabase("OrdersCookbookDb")
                .AddInterceptors(sp.GetRequiredService<ISaveChangesInterceptor>()));
        return services.BuildServiceProvider();
    }
}
```

### Explanation
1. `ConfigureStrongId<OrderId, Guid>()` registers `StrongIdValueConverter<OrderId, Guid>` without assembly reflection.
2. `IgnoreDomainEvents()` defensively ignores `DomainEvents` and `DrainDomainEvents` across all `IHasDomainEvents` entities.
3. `DomainEventsInterceptor` defaults to `DomainEventDispatchTiming.AfterCommit` (`BC-016`), dispatching drained events only after `SavedChangesAsync` succeeds; `BeforeCommit` mode automatically restores events on failure.

### Best Practices
- Always invoke `await dbContext.SaveChangesAsync(ct)` (`ADR-031`) because synchronous `SaveChanges()` calls `IDomainEventDispatcher.Dispatch`, whose default implementation throws `NotSupportedException` (`BC-017`).
- Use `EntityEqualityComparer.Create<TId>()` when comparing EF Core dynamic proxy instances against unproxied domain entities.

### Common Pitfalls
- Calling `ConfigureStrongIdsFromAssembly(...)` in Native AOT builds emits `IL2026`/`IL3050` warnings; prefer explicit `ConfigureStrongId<TId, TValue>()`.

---

## Recipe 5: Zero-Reflection Dapper Type Handlers & BCL Date/Time Registration

### Problem
Mapping strongly-typed identifiers (`IStrongId<,>` and `IEntityId<>`) and `DateOnly` / `DateTimeOffset` / `TimeOnly` values with Dapper requires custom `SqlMapper.TypeHandler<T>` adapters that avoid reflection and normalize timestamps to UTC.

### Solution
Use `StrongIdTypeHandler<TSelf, TValue>`, `EntityIdTypeHandler<TId>`, and `DapperBclTypeHandlerRegistry.RegisterAll()`, or emit compile-time registrations with `[assembly: GenerateDapperStrongIdRegistrations]`.

### Complete Code
```csharp
using System;
using System.Data;
using Dapper;
using EricksonLopez.SharedKernel.Dapper;

[assembly: GenerateDapperStrongIdRegistrations]

namespace EricksonLopez.SharedKernel.Cookbook;

public static class DapperBootstrap
{
    public static void ConfigureTypeHandlers()
    {
        // 1. Explicit AOT-safe registration per IStrongId<TSelf, TValue>
        DapperStrongIdRegistry.Register<OrderId, Guid>();

        // 2. Or invoke compile-time generated bulk registration from DapperRegistrationGenerator
        GeneratedDapperStrongIdRegistryExtensions.RegisterAllGeneratedStrongIds();

        // 3. Register IEntityId<TId> handler and BCL DateOnly/DateTimeOffset/TimeOnly handlers
        SqlMapper.AddTypeHandler(new EntityIdTypeHandler<InvoiceId>());
        DapperBclTypeHandlerRegistry.RegisterAll();
    }

    public static void PopulateParameter(IDbDataParameter parameter, OrderId orderId)
    {
        var handler = new StrongIdTypeHandler<OrderId, Guid>();
        handler.SetValue(parameter, orderId);
    }
}
```

### Explanation
1. `StrongIdTypeHandler<OrderId, Guid>` infers `DbType.Guid` statically from `typeof(Guid)` and parses `Guid`, `string`, or `byte[16]` values without boxing or dynamic code.
2. `EntityIdTypeHandler<InvoiceId>` handles core `IEntityId<TId>` structs via `static abstract Create(Guid)`.
3. `DapperBclTypeHandlerRegistry.RegisterAll()` registers `DateOnlyTypeHandler`, `DateTimeOffsetTypeHandler` (normalizing `Local`/`Unspecified` dates and offset-less strings to UTC), and `TimeOnlyTypeHandler`.

### Best Practices
- Prefer `[assembly: GenerateDapperStrongIdRegistrations]` + `GeneratedDapperStrongIdRegistryExtensions.RegisterAllGeneratedStrongIds()` over `RegisterFromAssembly` or `RegisterByConvention` in AOT-first applications.
- Guard `SqlMapper.AddTypeHandler` calls with `RuntimeFeature.IsDynamicCodeSupported` when targeting `PublishAot=true` without `Dapper.AOT`.

### Common Pitfalls
- Passing `null` or `DBNull` into `StrongIdTypeHandler<,>.Parse` throws `DataException`; ensure nullable database columns map to nullable types (`TId?`).

---

## Recipe 6: Compile-Time Persistence Metadata & `MetadataSourceGenerator`

### Problem
Building SQL mappers, multi-tenant filters, or audit-field injectors with runtime reflection fails Native AOT trimming (`IL2026`) and incurs reflection overhead on every query.

### Solution
Decorate entities with `[Table]`, `[Column]`, `[TenantScoped]`, and `[Audit]` from `EricksonLopez.SharedKernel.Persistence` and query `GeneratedMetadataRegistry.GetAllRawMetadata()` emitted at compile time by `MetadataSourceGenerator`.

### Complete Code
```csharp
using System;
using System.Linq;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.Persistence;
using EricksonLopez.SharedKernel.Persistence.Generated;

namespace EricksonLopez.SharedKernel.Cookbook;

[Table("invoices", Schema = "billing")]
[TenantScoped]
public sealed class TrackedInvoice : AggregateRoot<InvoiceId>
{
    [Column("invoice_id", IsPrimaryKey = true)]
    public new InvoiceId Id => base.Id;

    [Column("tenant_id")]
    public string TenantId { get; set; } = string.Empty;

    [Column("total_amount")]
    public decimal TotalAmount { get; set; }

    [Audit(AuditFieldType.CreatedAt)]
    [Column("created_at")]
    public DateTimeOffset CreatedAt { get; set; }

    [Audit(AuditFieldType.Version)]
    [Column("row_version")]
    public int Version { get; set; }

    public TrackedInvoice(InvoiceId id) : base(id) { }
}

public static class InvoiceMetadataConsumer
{
    public static void UpdateAmountZeroReflection(TrackedInvoice invoice, decimal newAmount)
    {
        EntityMetadata metadata = GeneratedMetadataRegistry
            .GetAllRawMetadata()
            .Single(m => m.ClrType == typeof(TrackedInvoice));

        PropertyMetadata amountCol = metadata.GetColumn(nameof(TrackedInvoice.TotalAmount));
        amountCol.SetValue(invoice, newAmount);
    }
}
```

### Explanation
1. `MetadataSourceGenerator` detects concrete classes inheriting `Entity<>` or `AggregateRoot<>` when `EricksonLopez.SharedKernel.Persistence` is referenced.
2. It emits `GeneratedMetadataRegistry.GetAllRawMetadata()` containing `EntityMetadata` records with pre-populated `PrimaryKeys`, `TenantColumn`, `SoftDeleteColumn`, `ConcurrencyToken`, and compiled `Getter`/`Setter` delegates.
3. `GetColumn(string)` uses a thread-safe `LazyInitializer.EnsureInitialized` dictionary for `O(1)` lookup, and `PropertyMetadata.GetValue<TEntity, TProperty>` / `SetValue<TEntity, TProperty>` avoid boxing when strongly-typed delegates are attached.

### Best Practices
- Pair `EricksonLopez.SharedKernel.Persistence` with `EricksonLopez.SharedKernel.SourceGenerators` (`OutputItemType="Analyzer" ReferenceOutputAssembly="false"`) so metadata is generated once at build time.
- Use `TryGetColumn(clrName, out var meta)` for optional properties to avoid `KeyNotFoundException`.

### Common Pitfalls
- Declaring an entity property with `init` instead of `set` causes `MetadataSourceGenerator` to emit `Setter: null`; `SetValue` becomes a safe no-op for read-only properties.

---

## Recipe 7: Native AOT JSON Serialization with `SharedKernelJsonModifiers`

### Problem
`DomainEvent` exposes `EventId` and `OccurredOn` backward-compatibility aliases alongside `Id` and `OccurredAt`, inflating JSON wire payloads by up to 35% unless stripped in an AOT-safe manner.

### Solution
Attach `SharedKernelJsonModifiers.IgnoreLegacyDomainEventAliases` to a source-generated `JsonSerializerContext` via `WithAddedModifier` for Native AOT builds, or use `StrongIdJsonConverterFactory` in reflection-enabled services.

### Complete Code
```csharp
using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using EricksonLopez.SharedKernel.Json;

namespace EricksonLopez.SharedKernel.Cookbook;

[JsonSerializable(typeof(CustomerRegisteredEvent))]
public partial class CookbookJsonContext : JsonSerializerContext;

public static class DomainEventJsonSerializer
{
    private static readonly JsonSerializerOptions CompactAotOptions = new()
    {
        TypeInfoResolver = CookbookJsonContext.Default.WithAddedModifier(
            SharedKernelJsonModifiers.IgnoreLegacyDomainEventAliases)
    };

    public static string SerializeCompact(CustomerRegisteredEvent domainEvent)
    {
        var typeInfo = CompactAotOptions.GetTypeInfo(typeof(CustomerRegisteredEvent));
        return JsonSerializer.Serialize(domainEvent, typeInfo);
    }
}
```

### Explanation
1. `WithAddedModifier(SharedKernelJsonModifiers.IgnoreLegacyDomainEventAliases)` mutates the cloned `JsonTypeInfo` during initialization before serialization begins.
2. Any property named `EventId` or `OccurredOn` on types assignable to `DomainEvent` is removed from `typeInfo.Properties`, leaving only canonical `Id` and `OccurredAt`.
3. No runtime reflection or dynamic code generation is triggered, keeping `PublishAot=true` completely warning-free (`0 IL2026 / IL3050`).

### Best Practices
- Apply `WithAddedModifier` once on a cached `JsonSerializerOptions` instance at startup rather than mutating an already-used `JsonSerializerContext.Default` property directly.
- Reserve `StrongIdJsonConverter<TSelf, TValue>` and `StrongIdJsonConverterFactory` for non-AOT hosts where dynamic converter resolution is explicitly permitted.

### Common Pitfalls
- Calling `SharedKernelJsonModifiers.IgnoreLegacyDomainEventAliases(SharedKernelShowcaseJsonContext.Default.MyEvent)` after the singleton context has already serialized an object throws `InvalidOperationException` because `JsonTypeInfo` becomes read-only.

---

## Recipe 8: OpenTelemetry Instrumentation & Declarative Domain Event Testing

### Problem
Production services require W3C distributed spans and multi-tenant metrics around domain event dispatch, while domain unit tests need a lightweight spy that drains and asserts emitted events without mocking frameworks.

### Solution
Decorate `IDomainEventDispatcher` with `OpenTelemetryDomainEventDispatcher`, register `AddSharedKernelInstrumentation()` on Tracer/Meter builders, and use `CollectEvents()` / `DomainEventCollector` in tests.

### Complete Code
```csharp
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using EricksonLopez.Events.Contracts;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.OpenTelemetry;
using EricksonLopez.SharedKernel.Testing;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace EricksonLopez.SharedKernel.Cookbook;

public sealed class ConsoleDispatcher : IDomainEventDispatcher
{
    public ValueTask DispatchAsync(IReadOnlyList<IDomainEvent> domainEvents, CancellationToken cancellationToken = default)
        => ValueTask.CompletedTask;
}

public static class ObservabilityAndTestingSample
{
    public static async Task RunAsync()
    {
        using var tracerProvider = Sdk.CreateTracerProviderBuilder()
            .AddSharedKernelInstrumentation()
            .Build();

        using var meterProvider = Sdk.CreateMeterProviderBuilder()
            .AddSharedKernelInstrumentation()
            .Build();

        IDomainEventDispatcher dispatcher = new OpenTelemetryDomainEventDispatcher(new ConsoleDispatcher());

        var customer = Customer.Register(CustomerId.Create(), "Ada Lovelace", "ada@example.com");
        var collector = customer.CollectEvents();
        var registered = collector.ExpectEvent<CustomerRegisteredEvent>(e => e.Email == "ada@example.com");

        await dispatcher.DispatchAsync([registered]);
        SharedKernelInstrumentation.RecordDomainEventDispatched(nameof(CustomerRegisteredEvent), "tenant-01");
        SharedKernelInstrumentation.RecordDispatchDuration(1.25, 1, "tenant-01");
    }
}
```

### Explanation
1. `OpenTelemetryDomainEventDispatcher` wraps `IDomainEventDispatcher`, opens a `DomainEvents.DispatchBatch` span plus per-event child spans with `domain_event.id`, `domain_event.type`, and `domain_event.occurred_at` tags, and records `domain_events.dispatched` and `domain_events.dispatch_duration` metrics.
2. `customer.CollectEvents()` drains events from `AggregateRoot<TId>` or `IHasDomainEvents` into `DomainEventCollector`, enabling `ExpectEvent<TEvent>(predicate)` assertions and `OfType<TEvent>()` queries.

### Best Practices
- Call `AddSharedKernelInstrumentation()` on both `TracerProviderBuilder` and `MeterProviderBuilder` so spans and histograms are exported under `SharedKernelInstrumentation.ActivitySourceName` (`"EricksonLopez.SharedKernel"`).
- Always inspect `collector.CollectedEvents` after calling `CollectFrom(...)`, as `CollectedEvents` returns a detached array snapshot (`BC-020`).

### Common Pitfalls
- Caching `var snapshot = collector.CollectedEvents;` before calling `collector.CollectFrom(agg)` will not reflect newly collected events (`BC-020`).
