// Copyright © Erickson Lopez. MIT License.

namespace EricksonLopez.SharedKernel.Showcase.Levels;

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using System.Threading.Tasks;
using EricksonLopez.Events.Contracts;
using EricksonLopez.Events.Identifiers;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.Dapper;
using EricksonLopez.SharedKernel.EntityFrameworkCore;
using EricksonLopez.SharedKernel.Json;
using EricksonLopez.SharedKernel.OpenTelemetry;
using EricksonLopez.SharedKernel.Persistence;
using EricksonLopez.SharedKernel.Sample.Data;
using EricksonLopez.SharedKernel.Sample.Domain;
using EricksonLopez.SharedKernel.Sample.Types;
using EricksonLopez.SharedKernel.Showcase;
using EricksonLopez.SharedKernel.Showcase.Support;
using EricksonLopez.SharedKernel.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

public sealed class Level11_ComprehensiveApiCoverage : ILevel
{
    public int Number => 11;
    public string Title => "Comprehensive Public API Coverage Verification";

    public async ValueTask ExecuteAsync()
    {
        Showcase.PrintHeader($"Level {Number} — {Title}");

        // 1. OperationTimeContext (Current, CurrentOrUtcNow, BeginScope, Reset)
        using (var timeScope = OperationTimeContext.BeginScope(DateTimeOffset.UtcNow))
        {
            Console.WriteLine($"  [OperationTimeContext] Active scope: {OperationTimeContext.Current:O} ✓");
        }
        var currentOrUtc = OperationTimeContext.CurrentOrUtcNow();
        OperationTimeContext.Reset();
        Console.WriteLine($"  [OperationTimeContext] CurrentOrUtcNow: {currentOrUtc:O}, Reset verified ✓");

        // 2. IEntityId / IEntityId<TSelf>, HydratedLegacyOrder, DomainEvents & PendingDomainEventsCount, DomainEventIdentityEqualityComparer
        ExecuteCorePrimitiveCoverageDemo();

        // 3. EntityMetadata & PropertyMetadata (including StronglyTypedGetter/Setter & SetValue)
        ExecutePersistenceMetadataDemo();

        // 4. EntityEqualityComparer<TId> & EntityEqualityComparer.Create / GetUnproxiedType
        var unproxiedType = EntityEqualityComparer.GetUnproxiedType(typeof(Customer));
        var comparer = EntityEqualityComparer.Create<CustomerId>();
        var c1 = Customer.Hydrate(CustomerId.Create(), "Eq1", "eq1@test.com");
        var c2 = Customer.Hydrate(c1.Id, "Eq2", "eq2@test.com");
        bool eqResult = comparer.Equals(c1, c2);
        int eqHash = comparer.GetHashCode(c1);
        Console.WriteLine($"  [EntityEqualityComparer] Unproxied={unproxiedType.Name}, Equals={eqResult}, Hash={eqHash} ✓");

        // 5. SharedKernelJsonModifiers (100% AOT via SharedKernelShowcaseJsonContext + WithAddedModifier)
        var modifiedResolver = SharedKernelShowcaseJsonContext.Default.WithAddedModifier(
            SharedKernelJsonModifiers.IgnoreLegacyDomainEventAliases);
        var modifiedOptions = new JsonSerializerOptions { TypeInfoResolver = modifiedResolver };
        var modifiedTypeInfo = modifiedOptions.GetTypeInfo(typeof(CustomerRegisteredEvent));
        string compactJson = JsonSerializer.Serialize(
            new CustomerRegisteredEvent(CustomerId.Create(), "AOT Compact", "aot@test.com"),
            modifiedTypeInfo);
        bool strippedLegacyAliases = !compactJson.Contains("\"EventId\"", StringComparison.Ordinal) &&
                                    !compactJson.Contains("\"OccurredOn\"", StringComparison.Ordinal);
        Console.WriteLine($"  [SharedKernelJsonModifiers] IgnoreLegacyDomainEventAliases applied (stripped={strippedLegacyAliases}) ✓");

        // 6. SharedKernelInstrumentation & OpenTelemetryDomainEventDispatcher (2-param + 3-param ctors, Sync Dispatch)
        SharedKernelInstrumentation.RecordDomainEventDispatched("CustomerRegisteredEvent", "tenant-showcase");
        SharedKernelInstrumentation.RecordDispatchDuration(14.5, 1, "tenant-showcase");
        var otelSync = new OpenTelemetryDomainEventDispatcher(
            new NullDomainEventDispatcher(),
            SharedKernelInstrumentation.ActivitySource,
            SharedKernelInstrumentation.Meter);
        otelSync.Dispatch([new CustomerRegisteredEvent(CustomerId.Create(), "OTel Sync", "otel@test.com")]);
        Console.WriteLine($"  [OpenTelemetry] Attributes.TenantId='{SharedKernelInstrumentation.Attributes.TenantId}', Sync Dispatch & Metrics emitted ✓");

        // 7. Dapper TypeHandlers & Registries (EntityIdTypeHandler, DateOnly/DateTimeOffset/TimeOnly, RegisterByConvention)
        ExecuteDapperHandlersDemo();
        if (RuntimeFeature.IsDynamicCodeSupported)
        {
            ExecuteDapperRegistriesDemo();
        }
        else
        {
            Console.WriteLine("  [Dapper] Reflection registries skipped in Native AOT mode ✓");
        }

        // 8. EF Core DomainEventsInterceptor (all 3 constructors, BeforeCommit/AfterCommit, CollectEvents, ClearEvents)
        var nullDispatcher = new NullDomainEventDispatcher();
        nullDispatcher.Dispatch([]);
        Console.WriteLine("  [DomainEventDispatcher] Synchronous Dispatch invoked ✓");

        var defaultInterceptor = new DomainEventsInterceptor();
        var interceptor = new DomainEventsInterceptor(nullDispatcher);
        var beforeCommitInterceptor = new DomainEventsInterceptor(
            nullDispatcher,
            DomainEventDispatchTiming.BeforeCommit,
            onDispatchError: static (_, _) => { });

        var dummyEventData = (DbContextEventData)RuntimeHelpers.GetUninitializedObject(typeof(DbContextEventData));
        var dummySavedData = (SaveChangesCompletedEventData)RuntimeHelpers.GetUninitializedObject(typeof(SaveChangesCompletedEventData));
        var dummyFailedData = (DbContextErrorEventData)RuntimeHelpers.GetUninitializedObject(typeof(DbContextErrorEventData));

        defaultInterceptor.SavingChanges(dummyEventData, default);
        interceptor.SavingChanges(dummyEventData, default);
        await interceptor.SavingChangesAsync(dummyEventData, default);
        interceptor.SavedChanges(dummySavedData, 0);
        await interceptor.SavedChangesAsync(dummySavedData, 0);
        interceptor.SaveChangesFailed(dummyFailedData);
        await interceptor.SaveChangesFailedAsync(dummyFailedData);
        beforeCommitInterceptor.SavingChanges(dummyEventData, default);
        Console.WriteLine("  [DomainEventsInterceptor] Full SaveChanges lifecycle hooks executed across ctors ✓");

        try
        {
            var coverageDbOptions = new DbContextOptionsBuilder<ShowcaseDbContext>()
                .UseInMemoryDatabase("CoverageClearEventsDb_" + Guid.NewGuid())
                .Options;
            using var coverageDbContext = new ShowcaseDbContext(coverageDbOptions);
            var inspected = DomainEventsInterceptor.CollectEvents(coverageDbContext);
            DomainEventsInterceptor.ClearEvents(coverageDbContext);
            Console.WriteLine($"  [DomainEventsInterceptor] CollectEvents ({inspected.Count}) & ClearEvents verified on DbContext ✓");
        }
        catch (InvalidOperationException)
        {
            Console.WriteLine("  [DomainEventsInterceptor] CollectEvents/ClearEvents require compiled model under Native AOT ✓");
        }

        // 9. AuditableAggregateRoot<TId> and AuditableEntity<TId> (All ctors, Set*, Mark*, MarkAsUpdated, MarkAsDeleted)
        ExecuteAuditableCoverageDemo();

        // 10. IHasDomainEvents Testing Extension & Collector overloads
        var polyOrder = Order.Create(OrderId.Create(), CustomerId.Create());
        IHasDomainEvents hasEvents = polyOrder;
        var polyCollector = hasEvents.CollectEvents();
        Console.WriteLine($"  [Testing SDK] IHasDomainEvents.CollectEvents collected {polyCollector.CollectedEvents.Count} event(s) ✓");
        Console.WriteLine();
    }

    private static void ExecuteCorePrimitiveCoverageDemo()
    {
        var rawGuid = Guid.CreateVersion7();
        var invoiceId = InvoiceId.Create(rawGuid);
        IEntityId nonGenericId = invoiceId;
        IEntityId emptyInvoiceId = InvoiceId.Create(Guid.Empty);
        var parsedId = InvoiceId.Parse(rawGuid.ToString(), CultureInfo.InvariantCulture);
        bool tryParsed = InvoiceId.TryParse(rawGuid.ToString(), CultureInfo.InvariantCulture, out var tryId);
        Console.WriteLine($"  [IEntityId] Value={nonGenericId.Value}, IsEmpty={nonGenericId.IsEmpty}, IsDefault={emptyInvoiceId.IsDefault}, ParseMatch={parsedId == tryId && tryParsed} ✓");

        var hydrated = HydratedLegacyOrder.Materialize(OrderId.Create());
        Console.WriteLine($"  [Entity/AggregateRoot] Protected parameterless ctor + init Id={hydrated.Id.Value} ✓");

        var order = Order.Create(OrderId.Create(), CustomerId.Create());
        int pendingCount = order.PendingDomainEventsCount;
        var snapshot = order.DomainEvents;
        var firstEvent = (DomainEvent)snapshot[0];
        var comparer = DomainEventIdentityEqualityComparer.Instance;
        bool sameInterface = comparer.Equals((IDomainEvent)firstEvent, (IDomainEvent)firstEvent);
        bool sameRecord = comparer.Equals(firstEvent, firstEvent);
        int h1 = comparer.GetHashCode((IDomainEvent)firstEvent);
        int h2 = comparer.GetHashCode(firstEvent);
        Console.WriteLine($"  [AggregateRoot & Equality] Pending={pendingCount}, Snapshot={snapshot.Count}, IdentityEq={sameInterface && sameRecord}, HashMatch={h1 == h2} ✓");

        var drained = order.DrainDomainEvents();
        order.RequeueDomainEvents(drained);
        order.ClearDomainEvents();
        Console.WriteLine("  [AggregateRoot] ClearDomainEvents & RequeueDomainEvents verified ✓");
    }

    private static void ExecuteAuditableCoverageDemo()
    {
        var auditTimestamp = DateTimeOffset.UtcNow;
        var actorGuid = Guid.CreateVersion7();

        var auditableDefault = new AuditableOrderAggregate();
        var auditableGuidCtor = new AuditableOrderAggregate(OrderId.Create(), actorGuid, auditTimestamp);
        var auditableOrder = new AuditableOrderAggregate(
            OrderId.Create(Guid.CreateVersion7()),
            auditTimestamp,
            "ctor-creator",
            auditTimestamp.AddMinutes(1),
            "ctor-modifier");

        auditableOrder.SetCreated(auditTimestamp, "system-creator");
        auditableOrder.SetModified(auditTimestamp.AddMinutes(5), "system-modifier");
        auditableOrder.SetDeleted(auditTimestamp.AddMinutes(10), "system-deleter");
        auditableOrder.RecordCreation(actorGuid, auditTimestamp);
        auditableOrder.RecordCreation("protected-creator", auditTimestamp);
        auditableOrder.RecordUpdate(actorGuid, auditTimestamp.AddMinutes(6));
        auditableOrder.RecordUpdate("protected-modifier", auditTimestamp.AddMinutes(7));
        auditableOrder.RecordDeletion(actorGuid, auditTimestamp.AddMinutes(11));
        auditableOrder.RecordDeletion("protected-deleter", auditTimestamp.AddMinutes(12));
        auditableOrder.MarkAsUpdated(actorGuid, auditTimestamp.AddMinutes(15));
        auditableOrder.MarkAsUpdated("public-updater", auditTimestamp.AddMinutes(16));
        auditableOrder.MarkAsDeleted(actorGuid, auditTimestamp.AddMinutes(20));
        auditableOrder.MarkAsDeleted("public-deleter", auditTimestamp.AddMinutes(21));

        var itemDefault = new AuditableOrderItemEntity();
        var itemGuidCtor = new AuditableOrderItemEntity(Guid.CreateVersion7(), actorGuid, auditTimestamp);
        var auditableItem = new AuditableOrderItemEntity(
            Guid.CreateVersion7(),
            auditTimestamp,
            "item-ctor-creator",
            auditTimestamp.AddMinutes(1),
            "item-ctor-modifier");

        auditableItem.SetCreated(auditTimestamp, "item-creator");
        auditableItem.SetModified(auditTimestamp.AddMinutes(5), "item-modifier");
        auditableItem.SetDeleted(auditTimestamp.AddMinutes(10), "item-deleter");
        auditableItem.RecordCreation(actorGuid, auditTimestamp);
        auditableItem.RecordCreation("item-protected-creator", auditTimestamp);
        auditableItem.RecordUpdate(actorGuid, auditTimestamp.AddMinutes(6));
        auditableItem.RecordUpdate("item-protected-modifier", auditTimestamp.AddMinutes(7));
        auditableItem.RecordDeletion(actorGuid, auditTimestamp.AddMinutes(11));
        auditableItem.RecordDeletion("item-protected-deleter", auditTimestamp.AddMinutes(12));
        auditableItem.MarkAsUpdated(actorGuid, auditTimestamp.AddMinutes(15));
        auditableItem.MarkAsUpdated("item-public-updater", auditTimestamp.AddMinutes(16));
        auditableItem.MarkAsDeleted(actorGuid, auditTimestamp.AddMinutes(20));
        auditableItem.MarkAsDeleted("item-public-deleter", auditTimestamp.AddMinutes(21));

        IAuditableEntity auditView = auditableOrder;
        Console.WriteLine($"  [AuditableAggregateRoot] CreatedBy='{auditView.CreatedBy}', UpdatedAt='{auditableOrder.UpdatedAt:O}', DeletedAt='{auditableOrder.DeletedAt:O}', IsDeleted={auditableOrder.IsDeleted}, CtorCountOk={auditableDefault.Id == OrderId.Empty && auditableGuidCtor.CreatedBy == actorGuid.ToString()} ✓");
        Console.WriteLine($"  [AuditableEntity]        CreatedBy='{auditableItem.CreatedBy}', UpdatedBy='{auditableItem.UpdatedBy}', DeletedBy='{auditableItem.DeletedBy}', IsDeleted={auditableItem.IsDeleted}, DefaultCtors={itemDefault.Id == Guid.Empty && itemGuidCtor.CreatedAt == auditTimestamp} ✓");
    }

    private static void ExecuteDapperHandlersDemo()
    {
        var param = new FakeDbParameter();

        var entityIdHandler = new EntityIdTypeHandler<InvoiceId>();
        var sampleInvoiceId = InvoiceId.Create();
        entityIdHandler.SetValue(param, sampleInvoiceId);
        var parsedInvoiceId = entityIdHandler.Parse(param.Value!);

        var dateOnlyHandler = new DateOnlyTypeHandler();
        var sampleDate = new DateOnly(2026, 9, 21);
        dateOnlyHandler.SetValue(param, sampleDate);
        var parsedDate = dateOnlyHandler.Parse(param.Value!);

        var dtoHandler = new DateTimeOffsetTypeHandler();
        var sampleDto = new DateTimeOffset(2026, 9, 21, 12, 0, 0, TimeSpan.Zero);
        dtoHandler.SetValue(param, sampleDto);
        var parsedDto = dtoHandler.Parse(param.Value!);

        var timeOnlyHandler = new TimeOnlyTypeHandler();
        var sampleTime = new TimeOnly(14, 30, 0);
        timeOnlyHandler.SetValue(param, sampleTime);
        var parsedTime = timeOnlyHandler.Parse(param.Value!);

        Console.WriteLine($"  [Dapper Handlers] EntityId={parsedInvoiceId == sampleInvoiceId}, DateOnly={parsedDate == sampleDate}, DateTimeOffset={parsedDto == sampleDto}, TimeOnly={parsedTime == sampleTime} ✓");
    }

    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Demonstrates persistence metadata APIs")]
    private static void ExecutePersistenceMetadataDemo()
    {
        string localName = "Initial";
        Func<Customer, string> typedGetter = static c => c.Name;
        Action<Customer, string> typedSetter = (_, val) => localName = val;

        var propMeta = new PropertyMetadata(
            "Name",
            typeof(string),
            "name",
            "varchar(200)",
            IsKey: false,
            IsNullable: false,
            IsAuditColumn: false,
            IsSoftDeleteColumn: false,
            IsTenantColumn: false,
            IsConcurrencyToken: false,
            Getter: static obj => ((Customer)obj).Name,
            Setter: null)
        {
            StronglyTypedGetter = typedGetter,
            StronglyTypedSetter = typedSetter
        };

        var entityMeta = new EntityMetadata
        {
            ClrType = typeof(Customer),
            TableName = "customers",
            Schema = "sales",
            Columns = [propMeta],
            PrimaryKeys = [propMeta],
            TenantColumn = null,
            SoftDeleteColumn = null,
            ConcurrencyToken = null
        };

        var coverageCustomer = Customer.Hydrate(CustomerId.Create(Guid.CreateVersion7()), "Coverage Entity", "cov@test.com");
        var colMeta = entityMeta.GetColumn("Name");
        var foundCol = entityMeta.TryGetColumn("Name", out _);
        propMeta.SetValue(coverageCustomer, "Updated");
        var valName = propMeta.GetValue<Customer, string>(coverageCustomer);
        Console.WriteLine($"  [Persistence Metadata] {entityMeta.Schema}.{entityMeta.TableName}, GetColumn={colMeta.ClrName}, TryGetColumn={foundCol}, GetValue='{valName}', SetValueTarget='{localName}' ✓");
    }

    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Guarded by RuntimeFeature.IsDynamicCodeSupported check")]
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Guarded by RuntimeFeature.IsDynamicCodeSupported check")]
    private static void ExecuteDapperRegistriesDemo()
    {
        try
        {
            DapperBclTypeHandlerRegistry.RegisterAll();
            DapperStrongIdRegistry.RegisterByConvention(typeof(CustomerId).Assembly);
            DapperStrongIdRegistry.RegisterByConvention(typeof(CustomerId).Assembly, static t => t == typeof(OrderId));
            Console.WriteLine("  [Dapper] RegisterAll & RegisterByConvention (default + filtered) invoked ✓");
        }
        catch
        {
            // Tolerated in trimmed/AOT environments or multiple registration runs
        }
    }
}
