// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using System.Threading;
using System.Threading.Tasks;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.Events.Contracts;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.Dapper;
using EricksonLopez.SharedKernel.Json;
using EricksonLopez.SharedKernel.NativeAotTests.Types;
using EricksonLopez.SharedKernel.OpenTelemetry;
using EricksonLopez.SharedKernel.Persistence;
using EricksonLopez.SharedKernel.Testing;

Console.WriteLine("=================================================");
Console.WriteLine(" EricksonLopez.SharedKernel NativeAOT Test Suite ");
Console.WriteLine("=================================================");

int passedTests = 0;

void Assert([DoesNotReturnIf(false)] bool condition, string testName)
{
    if (!condition)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"[FAIL] {testName}");
        Console.ResetColor();
        throw new InvalidOperationException($"Assertion failed for: {testName}");
    }

    passedTests++;
    Console.WriteLine($"[PASS] {testName}");
}

// ── 1. Entity<TId> Tests ────────────────────────────────────────────────────
Console.WriteLine("\n--- Running Entity<TId> Tests ---");

var entityId1 = Guid.NewGuid();
var entityId2 = Guid.NewGuid();
var entityA1 = new OrderEntity(entityId1, "Item A");
var entityA2 = new OrderEntity(entityId1, "Item A Modified");
var entityB = new OrderEntity(entityId2, "Item B");
var differentTypeEntity = new CustomerEntity(entityId1, "Customer 1");

Assert(entityA1.Id == entityId1, "Entity.Id returns assigned identifier");
Assert(entityA1.Equals(entityA2), "Entity.Equals(other) returns true for same ID and same Type");
Assert(entityA1.Equals((object)entityA2), "Entity.Equals(object) returns true for same ID and same Type");
Assert(entityA1 == entityA2, "operator == returns true for same ID and same Type");
Assert(!(entityA1 != entityA2), "operator != returns false for same ID and same Type");
Assert(entityA1.GetHashCode() == entityA2.GetHashCode(), "Entity.GetHashCode() matches for same ID and same Type");

Assert(!entityA1.Equals(entityB), "Entity.Equals returns false for different ID");
Assert(entityA1 != entityB, "operator != returns true for different ID");
Assert(!entityA1.Equals(differentTypeEntity), "Entity.Equals returns false for different concrete Type with same ID");
Assert(!entityA1.Equals(null), "Entity.Equals(null) returns false");
Assert(!entityA1.Equals(new object()), "Entity.Equals(nonEntityObject) returns false");

OrderEntity? nullEntity1 = null;
OrderEntity? nullEntity2 = null;
Assert(nullEntity1 == nullEntity2, "operator == returns true for two null entities");
Assert(entityA1 != nullEntity1, "operator != returns true for entity and null");

bool defaultIdThrows = false;
try
{
    _ = new OrderEntity(Guid.Empty, "Invalid");
}
catch (ArgumentException)
{
    defaultIdThrows = true;
}
Assert(defaultIdThrows, "Entity constructor throws ArgumentException on default/empty identity");

IEntity<Guid> ientity = entityA1;
Assert(ientity.Id == entityId1, "IEntity<TId>.Id is accessible via interface");

// ── 2. AggregateRoot<TId> & DomainEvent Tests ───────────────────────────────
Console.WriteLine("\n--- Running AggregateRoot<TId> & DomainEvent Tests ---");

var aggId = Guid.NewGuid();
var emptyAggregate = OrderAggregate.Hydrate(aggId, "Empty Order");

var drainedEmpty = emptyAggregate.DrainDomainEvents();
Assert(drainedEmpty != null, "AggregateRoot.DrainDomainEvents is never null");
Assert(drainedEmpty.Count == 0, "AggregateRoot.DrainDomainEvents is empty before any event is raised (zero alloc)");

var activeAggregate = OrderAggregate.Create(aggId, "Active Order");
activeAggregate.AddItem("Second Item");

bool nullEventThrows = false;
try
{
    activeAggregate.RaiseInvalidNullEvent();
}
catch (ArgumentNullException)
{
    nullEventThrows = true;
}
Assert(nullEventThrows, "RaiseDomainEvent throws ArgumentNullException when null event is provided");

// Polymorphic access via IHasDomainEvents and IAggregateRoot
IAggregateRoot iAggregateRoot = activeAggregate;
IHasDomainEvents iHasDomainEvents = activeAggregate;
Assert(iAggregateRoot != null, "AggregateRoot implements IAggregateRoot");

var activeEvents = iHasDomainEvents.DrainDomainEvents();
Assert(activeEvents.Count == 2, "IHasDomainEvents.DrainDomainEvents exposes and detaches recorded events");

var firstEvent = activeEvents[0];
Assert(firstEvent is OrderPlacedDomainEvent, "DomainEvent is of correct concrete type");
Assert(!firstEvent.Id.IsEmpty, "DomainEvent.Id is generated and non-empty");
Assert(firstEvent.OccurredAt <= DateTimeOffset.UtcNow, "DomainEvent.OccurredAt timestamp is valid UTC");

var secondDrain = activeAggregate.DrainDomainEvents();
Assert(secondDrain.Count == 0, "Subsequent DrainDomainEvents returns empty collection");

// ── 3. Strongly Typed ID (IStrongId) Tests ─────────────────────────────────
Console.WriteLine("\n--- Running Strongly-Typed ID Tests ---");

var strongGuid = Guid.NewGuid();
var strongOrderId1 = OrderStrongId.Create(strongGuid);
var strongOrderId2 = new OrderStrongId(strongGuid);
var strongOrderId3 = new OrderStrongId(Guid.NewGuid());

Assert(strongOrderId1.Value == strongGuid, "IStrongId.Value retrieves primitive underlying value");
Assert(strongOrderId1 == strongOrderId2, "StrongId structural equality holds for same value");
Assert(strongOrderId1 != strongOrderId3, "StrongId inequality holds for different value");

var strongAggregate = new StronglyTypedOrderAggregate(strongOrderId1);
Assert(strongAggregate.Id.Value == strongGuid, "AggregateRoot<IStrongId> works seamlessly");

// ── 4. ValueObject Tests (Class & Struct) ──────────────────────────────────
Console.WriteLine("\n--- Running ValueObject Tests ---");

// 4a. Reference ValueObject (Class)
var addr1 = new AddressVo("123 Main St", "Metropolis", "10001");
var addr2 = new AddressVo("123 Main St", "Metropolis", "10001");
var addr3 = new AddressVo("456 Other St", "Metropolis", "10001");

Assert(addr1 == addr2, "Reference ValueObject equality holds for matching properties");
Assert(addr1 != addr3, "Reference ValueObject inequality holds for different properties");
Assert(addr1.GetHashCode() == addr2.GetHashCode(), "Reference ValueObject GetHashCode matches for equal instances");

var modifiedAddr = addr1 with { Street = "789 New St" };
Assert(modifiedAddr.Street == "789 New St", "Reference ValueObject with-expression non-destructive mutation works");
Assert(modifiedAddr.City == "Metropolis", "Reference ValueObject with-expression preserves unmodified properties");
Assert(addr1.Street == "123 Main St", "Original Reference ValueObject remains unchanged (immutable)");

// 4b. Struct ValueObject (Stack-allocated readonly record struct)
var money1 = new MoneyVo(100.00m, "USD");
var money2 = new MoneyVo(100.00m, "USD");
var money3 = new MoneyVo(200.00m, "EUR");

Assert(money1 == money2, "Struct ValueObject equality holds for matching fields");
Assert(money1 != money3, "Struct ValueObject inequality holds for different fields");
Assert(money1.GetHashCode() == money2.GetHashCode(), "Struct ValueObject GetHashCode matches for equal instances");

var modifiedMoney = money1 with { Amount = 150.00m };
Assert(modifiedMoney.Amount == 150.00m, "Struct ValueObject with-expression non-destructive mutation works");
Assert(modifiedMoney.Currency == "USD", "Struct ValueObject with-expression preserves unmodified fields");
Assert(money1.Amount == 100.00m, "Original Struct ValueObject remains unchanged (immutable)");

var structVoAttr = typeof(MoneyVo).GetCustomAttribute<ValueObjectAttribute>();
Assert(structVoAttr != null, "ValueObjectAttribute on struct is preserved under NativeAOT trimming");

// ── 5. Auditable, IEntityId<TSelf> & OperationTimeContext Tests ─────────────
Console.WriteLine("\n--- Running Auditable, IEntityId & OperationTimeContext Tests ---");

var fixedNow = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
using (OperationTimeContext.BeginScope(fixedNow))
{
    Assert(OperationTimeContext.Current == fixedNow, "OperationTimeContext.BeginScope sets ambient UTC timestamp");
    var invId = InvoiceEntityId.Create(Guid.NewGuid());
    IEntityId invInterface = invId;
    Assert(!invInterface.IsEmpty && !invInterface.IsDefault, "IEntityId non-empty check holds under AOT");

    var audAggregate = new AuditableInvoiceAggregate(invId, fixedNow, "aot-runner");
    audAggregate.MarkAsUpdated("aot-updater", fixedNow.AddMinutes(5));
    audAggregate.MarkAsDeleted("aot-deleter", fixedNow.AddMinutes(10));
    Assert(audAggregate.IsDeleted && audAggregate.UpdatedBy == "aot-updater", "AuditableAggregateRoot mutators work under AOT");
}
Assert(OperationTimeContext.Current is null, "OperationTimeContext scope restores to null on dispose");

// ── 6. Persistence Metadata Tests ───────────────────────────────────────────
Console.WriteLine("\n--- Running Persistence Metadata Tests ---");

var totalMeta = new PropertyMetadata(
    ClrName: "Total",
    ClrType: typeof(decimal),
    ColumnName: "total",
    DatabaseType: "numeric",
    IsKey: false,
    IsNullable: false,
    IsAuditColumn: false,
    IsSoftDeleteColumn: false,
    IsTenantColumn: false,
    IsConcurrencyToken: false,
    Getter: static o => ((AotPersistenceOrder)o).Total,
    Setter: static (o, v) => ((AotPersistenceOrder)o).Total = (decimal)v!);

var entityMeta = new EntityMetadata
{
    ClrType = typeof(AotPersistenceOrder),
    TableName = "aot_orders",
    Schema = "public",
    Columns = [totalMeta],
    PrimaryKeys = []
};
var targetOrder = new AotPersistenceOrder { Total = 42.5m };
totalMeta.SetValue(targetOrder, 99.5m);
Assert(entityMeta.GetColumn("Total").GetValue<AotPersistenceOrder, decimal>(targetOrder) == 99.5m, "Persistence EntityMetadata & PropertyMetadata work under AOT");

// ── 7. Dapper TypeHandler & AOT Registry Tests ──────────────────────────────
Console.WriteLine("\n--- Running Dapper AOT Tests ---");

if (System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported)
{
    DapperBclTypeHandlerRegistry.RegisterAll();
    DapperStrongIdRegistry.Register<OrderStrongId, Guid>();
}

var strongIdHandler = new StrongIdTypeHandler<OrderStrongId, Guid>();
var strongIdParam = new AotDbParameter();
var testOrderGuid = Guid.NewGuid();
strongIdHandler.SetValue(strongIdParam, OrderStrongId.Create(testOrderGuid));
Assert(strongIdParam.DbType == DbType.Guid && strongIdHandler.Parse(testOrderGuid).Value == testOrderGuid, "StrongIdTypeHandler works under AOT");

var entityIdHandler = new EntityIdTypeHandler<InvoiceEntityId>();
var idParam = new AotDbParameter();
var testInvGuid = Guid.NewGuid();
entityIdHandler.SetValue(idParam, InvoiceEntityId.Create(testInvGuid));
Assert(idParam.DbType == DbType.Guid && entityIdHandler.Parse(testInvGuid).Value == testInvGuid, "EntityIdTypeHandler works under AOT");

var dtoHandler = new DateTimeOffsetTypeHandler();
var dtoParsed = dtoHandler.Parse("2026-09-01 12:00:00");
Assert(dtoParsed.Offset == TimeSpan.Zero, "DateTimeOffsetTypeHandler normalizes offset-less string to UTC under AOT");

var dateHandler = new DateOnlyTypeHandler();
Assert(dateHandler.Parse("2026-09-01") == new DateOnly(2026, 9, 1), "DateOnlyTypeHandler parses ISO date under AOT");

var timeHandler = new TimeOnlyTypeHandler();
Assert(timeHandler.Parse("14:30:00") == new TimeOnly(14, 30, 0), "TimeOnlyTypeHandler parses time under AOT");

// ── 8. Json Modifiers + Source-Generated JsonSerializerContext Tests ─────────
Console.WriteLine("\n--- Running System.Text.Json Source-Gen & Modifiers Tests ---");

var modifiedResolver = AotSmokeJsonContext.Default.WithAddedModifier(SharedKernelJsonModifiers.IgnoreLegacyDomainEventAliases);
var jsonOptions = new JsonSerializerOptions { TypeInfoResolver = modifiedResolver };
var eventTypeInfo = (JsonTypeInfo<OrderPlacedDomainEvent>)modifiedResolver.GetTypeInfo(typeof(OrderPlacedDomainEvent), jsonOptions)!;
var evtForJson = new OrderPlacedDomainEvent(Guid.NewGuid(), "AOT JSON");
var serializedEvent = JsonSerializer.Serialize(evtForJson, eventTypeInfo);
Assert(serializedEvent.Contains("\"Id\":") && !serializedEvent.Contains("\"EventId\":"), "SharedKernelJsonModifiers removes legacy EventId alias under AOT");

// ── 9. OpenTelemetry Dispatcher & Testing Collector Tests ───────────────────
Console.WriteLine("\n--- Running OpenTelemetry & Testing Harness Tests ---");

var collector = activeAggregate.CollectEvents();
Assert(collector.CollectedEvents.Count == 0, "Testing DomainEventCollector works under AOT");
activeAggregate.AddItem("OTel Item");
var otelInner = new AotNoOpDispatcher();
var otelDispatcher = new OpenTelemetryDomainEventDispatcher(otelInner);
var otelEvents = activeAggregate.DrainDomainEvents();
otelDispatcher.Dispatch(otelEvents);
Assert(otelInner.DispatchedCount == 1, "OpenTelemetryDomainEventDispatcher dispatches synchronously under AOT");

Console.WriteLine("\n=================================================");
Console.WriteLine($" ALL {passedTests} NATIVE AOT SUITE TESTS PASSED SUCCESSFULLY! ");
Console.WriteLine("=== AOT Validator: OK ===");
Console.WriteLine("=================================================");

namespace EricksonLopez.SharedKernel.NativeAotTests.Types
{

    public sealed record OrderPlacedDomainEvent(Guid OrderId, string Name) : DomainEvent;

    public sealed record OrderItemAddedDomainEvent(string ItemName) : DomainEvent;

    public sealed class OrderEntity : Entity<Guid>
    {
        public string Name { get; }

        public OrderEntity(Guid id, string name) : base(id)
        {
            Name = name;
        }
    }

    public sealed class CustomerEntity : Entity<Guid>
    {
        public string Name { get; }

        public CustomerEntity(Guid id, string name) : base(id)
        {
            Name = name;
        }
    }

    public sealed class OrderAggregate : AggregateRoot<Guid>
    {
        public string Name { get; private set; }

        private OrderAggregate(Guid id, string name) : base(id)
        {
            Name = name;
        }

        public static OrderAggregate Create(Guid id, string name)
        {
            var agg = new OrderAggregate(id, name);
            agg.RaiseDomainEvent(new OrderPlacedDomainEvent(id, name));
            return agg;
        }

        public static OrderAggregate Hydrate(Guid id, string name)
        {
            return new OrderAggregate(id, name);
        }

        public void AddItem(string itemName)
        {
            RaiseDomainEvent(new OrderItemAddedDomainEvent(itemName));
        }

        public void RaiseInvalidNullEvent()
        {
            RaiseDomainEvent(null!);
        }
    }

    public readonly record struct OrderStrongId(Guid Value) : IStrongId<OrderStrongId, Guid>
    {
        public static string PrimitiveName => nameof(OrderStrongId);
        public bool IsDefault => Value == Guid.Empty;
        public static OrderStrongId Empty => new(Guid.Empty);
        public static OrderStrongId Create() => new(Guid.NewGuid());
        public static OrderStrongId Create(Guid value) => new(value);
        public static bool TryCreate(Guid value, out OrderStrongId result, out global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError validationError)
        {
            result = new(value);
            validationError = default;
            return true;
        }
    }

    public sealed class StronglyTypedOrderAggregate : AggregateRoot<OrderStrongId>
    {
        public StronglyTypedOrderAggregate(OrderStrongId id) : base(id) { }
    }

    public sealed record AddressVo(string Street, string City, string ZipCode) : ValueObject;

    [ValueObject]
    public readonly record struct MoneyVo(decimal Amount, string Currency);

    public readonly record struct InvoiceEntityId(Guid Value) : IEntityId<InvoiceEntityId>
    {
        public static InvoiceEntityId Create(Guid value) => new(value);
        public static InvoiceEntityId Parse(string s, IFormatProvider? provider) => new(Guid.Parse(s, provider));
        public static bool TryParse(string? s, IFormatProvider? provider, out InvoiceEntityId result)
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

    public sealed class AuditableInvoiceAggregate : AuditableAggregateRoot<InvoiceEntityId>
    {
        public AuditableInvoiceAggregate(InvoiceEntityId id, DateTimeOffset createdAt, string? createdBy)
            : base(id, createdAt, createdBy) { }
    }

    public sealed class AotPersistenceOrder
    {
        public decimal Total { get; set; }
    }

    public sealed class AotDbParameter : IDbDataParameter
    {
        public DbType DbType { get; set; }
        public ParameterDirection Direction { get; set; }
        public bool IsNullable => false;
        [AllowNull]
        public string ParameterName { get; set; } = string.Empty;
        [AllowNull]
        public string SourceColumn { get; set; } = string.Empty;
        public DataRowVersion SourceVersion { get; set; }
        public object? Value { get; set; }
        public byte Precision { get; set; }
        public byte Scale { get; set; }
        public int Size { get; set; }
    }

    public sealed class AotNoOpDispatcher : IDomainEventDispatcher
    {
        public int DispatchedCount { get; private set; }
        public void Dispatch(IReadOnlyList<IDomainEvent> domainEvents) => DispatchedCount += domainEvents.Count;
        public ValueTask DispatchAsync(IReadOnlyList<IDomainEvent> domainEvents, CancellationToken cancellationToken = default)
        {
            DispatchedCount += domainEvents.Count;
            return ValueTask.CompletedTask;
        }
    }

    [JsonSerializable(typeof(OrderPlacedDomainEvent))]
    public partial class AotSmokeJsonContext : JsonSerializerContext;
}


