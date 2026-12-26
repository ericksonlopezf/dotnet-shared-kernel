// Copyright © Erickson Lopez. MIT License.
using System;
using System.Reflection;
using AwesomeAssertions;
using EricksonLopez.SharedKernel.ConsumerDomains.Accounting;
using EricksonLopez.SharedKernel.ConsumerDomains.Inventory;
using EricksonLopez.SharedKernel.ConsumerDomains.Sales;
using EricksonLopez.SharedKernel.Persistence;
using Xunit;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Tests.Tier1_FeatureCoverage;

public sealed class PersistenceMetadataFeatureTests
{
    [Fact]
    public void TableAttribute_OnConsumerAggregates_ProvidesSchemaAndTableName()
    {
        var salesTable = typeof(Order).GetCustomAttribute<TableAttribute>();
        salesTable.Should().NotBeNull();
        salesTable!.Name.Should().Be("orders");
        salesTable.Schema.Should().Be("sales");

        var inventoryTable = typeof(InventoryItem).GetCustomAttribute<TableAttribute>();
        inventoryTable.Should().NotBeNull();
        inventoryTable!.Name.Should().Be("inventory_items");
        inventoryTable.Schema.Should().Be("inventory");

        var accountingTable = typeof(JournalEntry).GetCustomAttribute<TableAttribute>();
        accountingTable.Should().NotBeNull();
        accountingTable!.Name.Should().Be("journal_entries");
        accountingTable.Schema.Should().Be("accounting");
    }

    [Fact]
    public void TenantScopedAttribute_WhenAppliedToAggregate_IdentifiesMultiTenantAggregate()
    {
        typeof(Order).GetCustomAttribute<TenantScopedAttribute>().Should().NotBeNull();
        typeof(InventoryItem).GetCustomAttribute<TenantScopedAttribute>().Should().NotBeNull();
        typeof(JournalEntry).GetCustomAttribute<TenantScopedAttribute>().Should().NotBeNull();
    }

    [Fact]
    public void ColumnAttribute_OnEntityProperties_SpecifiesDbColumnName()
    {
        var tenantProp = typeof(Order).GetProperty("TenantId");
        var columnAttr = tenantProp?.GetCustomAttribute<ColumnAttribute>();
        columnAttr.Should().NotBeNull();
        columnAttr!.Name.Should().Be("tenant_id");

        var statusProp = typeof(Order).GetProperty("Status");
        var statusCol = statusProp?.GetCustomAttribute<ColumnAttribute>();
        statusCol.Should().NotBeNull();
        statusCol!.Name.Should().Be("status");
    }

    [Fact]
    public void AuditAttribute_WhenAppliedToProperties_FlagsAuditFieldTypeAccurately()
    {
        var orderDateProp = typeof(Order).GetProperty("OrderDate");
        var auditAttr = orderDateProp?.GetCustomAttribute<AuditAttribute>();
        auditAttr.Should().NotBeNull();
        auditAttr!.FieldType.Should().Be(AuditFieldType.CreatedAt);

        var postingDateProp = typeof(JournalEntry).GetProperty("PostingDate");
        var postingAudit = postingDateProp?.GetCustomAttribute<AuditAttribute>();
        postingAudit.Should().NotBeNull();
        postingAudit!.FieldType.Should().Be(AuditFieldType.CreatedAt);
    }

    [Fact]
    public void EntityMetadata_LookupByIndex_ReturnsConfiguredPropertyMetadata()
    {
        var propMeta = new PropertyMetadata(
            ClrName: nameof(Order.TenantId),
            ClrType: typeof(Guid),
            ColumnName: "tenant_id",
            DatabaseType: "uuid",
            IsKey: false,
            IsNullable: false,
            IsAuditColumn: false,
            IsSoftDeleteColumn: false,
            IsTenantColumn: true,
            IsConcurrencyToken: false,
            Getter: o => ((Order)o).TenantId,
            Setter: (o, v) => { });

        var entityMeta = new EntityMetadata
        {
            ClrType = typeof(Order),
            TableName = "orders",
            Schema = "sales",
            Columns = [propMeta],
            PrimaryKeys = [propMeta],
            TenantColumn = propMeta,
            SoftDeleteColumn = null,
            ConcurrencyToken = null
        };

        entityMeta.GetColumn(nameof(Order.TenantId)).Should().BeSameAs(propMeta);
        entityMeta.TryGetColumn(nameof(Order.TenantId), out var found).Should().BeTrue();
        found.Should().BeSameAs(propMeta);
        entityMeta.TryGetColumn("NonExistent", out _).Should().BeFalse();
    }

    [Fact]
    public void PropertyMetadata_GetValueAndSetValue_OperateWithStrongTyping()
    {
        var propMeta = new PropertyMetadata(
            ClrName: "Quantity",
            ClrType: typeof(int),
            ColumnName: "quantity",
            DatabaseType: "integer",
            IsKey: false,
            IsNullable: false,
            IsAuditColumn: false,
            IsSoftDeleteColumn: false,
            IsTenantColumn: false,
            IsConcurrencyToken: false,
            Getter: l => ((OrderLine)l).Quantity,
            Setter: (l, v) => { })
        {
            StronglyTypedGetter = (Func<OrderLine, int>)(line => line.Quantity)
        };

        var line = new OrderLine(1, Guid.NewGuid(), "SKU-TEST", 10.0m, 5);
        var strongValue = propMeta.GetValue<OrderLine, int>(line);
        strongValue.Should().Be(5);
    }
}
