// Copyright © Erickson Lopez. MIT License.
using System;
using System.Reflection;
using AwesomeAssertions;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.ConsumerDomains.Accounting;
using EricksonLopez.SharedKernel.ConsumerDomains.Purchases;
using EricksonLopez.SharedKernel.ConsumerDomains.Sales;
using EricksonLopez.SharedKernel.Persistence;
using Xunit;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Tests.Tier3_CrossFeatureCombinations;

public sealed class TimeScopingWithPersistenceMetadataTests
{
    [Fact]
    public void CreateAggregate_WithinTimeScope_SetsAuditTimestampToScopedTime()
    {
        var fixedTime = new DateTimeOffset(2026, 4, 15, 14, 0, 0, TimeSpan.Zero);

        using (OperationTimeContext.BeginScope(fixedTime))
        {
            var order = Order.Create(OrderId.New(), Guid.NewGuid(), CustomerReference.New());
            var po = PurchaseOrder.Create(PurchaseOrderId.New(), Guid.NewGuid(), SupplierId.New());
            var entry = JournalEntry.Create(JournalEntryId.New(), Guid.NewGuid(), "REF-AUDIT");

            order.OrderDate.Should().Be(fixedTime);
            po.CreatedAt.Should().Be(fixedTime);
            entry.PostingDate.Should().Be(fixedTime);
        }
    }

    [Fact]
    public void PropertyMetadata_TypedGetter_ExtractsAuditTimestampAccurately()
    {
        var fixedTime = new DateTimeOffset(2026, 9, 21, 11, 15, 0, TimeSpan.Zero);

        var auditMeta = new PropertyMetadata(
            ClrName: nameof(Order.OrderDate),
            ClrType: typeof(DateTimeOffset),
            ColumnName: "order_date",
            DatabaseType: "timestamptz",
            IsKey: false,
            IsNullable: false,
            IsAuditColumn: true,
            IsSoftDeleteColumn: false,
            IsTenantColumn: false,
            IsConcurrencyToken: false,
            Getter: o => ((Order)o).OrderDate,
            Setter: (o, v) => { })
        {
            StronglyTypedGetter = (Func<Order, DateTimeOffset>)(o => o.OrderDate)
        };

        using (OperationTimeContext.BeginScope(fixedTime))
        {
            var order = Order.Create(OrderId.New(), Guid.NewGuid(), CustomerReference.New());
            var retrievedDate = auditMeta.GetValue<Order, DateTimeOffset>(order);

            retrievedDate.Should().Be(fixedTime);
        }
    }

    [Fact]
    public void PersistenceAttributes_OnScopedAuditedEntities_CoexistAccurately()
    {
        var type = typeof(PurchaseOrder);

        var tableAttr = type.GetCustomAttribute<TableAttribute>();
        var tenantAttr = type.GetCustomAttribute<TenantScopedAttribute>();

        tableAttr.Should().NotBeNull();
        tableAttr!.Name.Should().Be("purchase_orders");
        tableAttr.Schema.Should().Be("purchases");

        tenantAttr.Should().NotBeNull();

        var createdAtProp = type.GetProperty(nameof(PurchaseOrder.CreatedAt));
        var auditAttr = createdAtProp?.GetCustomAttribute<AuditAttribute>();
        auditAttr.Should().NotBeNull();
        auditAttr!.FieldType.Should().Be(AuditFieldType.CreatedAt);
    }

    [Fact]
    public void OperationTimeScope_UponDisposal_RestoresLiveClockForSubsequentEntities()
    {
        var pastTime = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);

        using (OperationTimeContext.BeginScope(pastTime))
        {
            var orderPast = Order.Create(OrderId.New(), Guid.NewGuid(), CustomerReference.New());
            orderPast.OrderDate.Should().Be(pastTime);
        }

        var beforeCurrent = DateTimeOffset.UtcNow;
        var orderPresent = Order.Create(OrderId.New(), Guid.NewGuid(), CustomerReference.New());
        var afterCurrent = DateTimeOffset.UtcNow;

        orderPresent.OrderDate.Should().BeOnOrAfter(beforeCurrent).And.BeOnOrBefore(afterCurrent);
    }

    [Fact]
    public void EntityMetadata_CompiledAccessor_HandlesBothAuditAndTenantProperties()
    {
        var tenantMeta = new PropertyMetadata(
            ClrName: nameof(JournalEntry.TenantId),
            ClrType: typeof(Guid),
            ColumnName: "tenant_id",
            DatabaseType: "uuid",
            IsKey: false,
            IsNullable: false,
            IsAuditColumn: false,
            IsSoftDeleteColumn: false,
            IsTenantColumn: true,
            IsConcurrencyToken: false,
            Getter: e => ((JournalEntry)e).TenantId,
            Setter: (e, v) => { });

        var dateMeta = new PropertyMetadata(
            ClrName: nameof(JournalEntry.PostingDate),
            ClrType: typeof(DateTimeOffset),
            ColumnName: "posting_date",
            DatabaseType: "timestamptz",
            IsKey: false,
            IsNullable: false,
            IsAuditColumn: true,
            IsSoftDeleteColumn: false,
            IsTenantColumn: false,
            IsConcurrencyToken: false,
            Getter: e => ((JournalEntry)e).PostingDate,
            Setter: (e, v) => { });

        var tenantId = Guid.NewGuid();
        var scopeTime = new DateTimeOffset(2026, 12, 31, 23, 59, 59, TimeSpan.Zero);

        using (OperationTimeContext.BeginScope(scopeTime))
        {
            var entry = JournalEntry.Create(JournalEntryId.New(), tenantId, "REF-COMPILED");

            tenantMeta.Getter(entry).Should().Be(tenantId);
            dateMeta.Getter(entry).Should().Be(scopeTime);
        }
    }
}
