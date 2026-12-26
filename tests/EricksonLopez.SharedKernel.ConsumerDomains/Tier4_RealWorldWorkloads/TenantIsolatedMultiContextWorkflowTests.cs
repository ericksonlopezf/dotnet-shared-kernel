// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Reflection;
using AwesomeAssertions;
using EricksonLopez.SharedKernel.ConsumerDomains.Accounting;
using EricksonLopez.SharedKernel.ConsumerDomains.Identity;
using EricksonLopez.SharedKernel.ConsumerDomains.Inventory;
using EricksonLopez.SharedKernel.ConsumerDomains.Purchases;
using EricksonLopez.SharedKernel.ConsumerDomains.Sales;
using EricksonLopez.SharedKernel.Persistence;
using Xunit;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Tests.Tier4_RealWorldWorkloads;

public sealed class TenantIsolatedMultiContextWorkflowTests
{
    [Fact]
    public void TenantWorkloads_AcrossDistinctTenants_MaintainStrictDataIsolation()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();

        // Tenant A Orders & Inventory
        var orderA = Order.Create(OrderId.New(), tenantA, CustomerReference.New());
        var invA = InventoryItem.Create(InventoryItemId.New(), tenantA, "SKU-SHARED", WarehouseId.New(), 100);

        // Tenant B Orders & Inventory
        var orderB = Order.Create(OrderId.New(), tenantB, CustomerReference.New());
        var invB = InventoryItem.Create(InventoryItemId.New(), tenantB, "SKU-SHARED", WarehouseId.New(), 5);

        orderA.TenantId.Should().Be(tenantA);
        orderB.TenantId.Should().Be(tenantB);
        invA.TenantId.Should().Be(tenantA);
        invB.TenantId.Should().Be(tenantB);

        // Tenant A consumes stock
        invA.ReserveStock(50, orderA.Id.Value);

        // Tenant A stock changes, Tenant B stock remains unchanged!
        invA.AvailableQuantity.Should().Be(50);
        invB.AvailableQuantity.Should().Be(5);
    }

    [Fact]
    public void BoundedContextEntities_WithEmptyTenantId_RejectCreation()
    {
        var emptyTenant = Guid.Empty;

        // Sales
        Action actSales = () => Order.Create(OrderId.New(), emptyTenant, CustomerReference.New());
        actSales.Should().Throw<ArgumentException>().WithMessage("*TenantId*");

        // Purchases
        Action actPurchases = () => PurchaseOrder.Create(PurchaseOrderId.New(), emptyTenant, SupplierId.New());
        actPurchases.Should().Throw<ArgumentException>().WithMessage("*TenantId*");

        // Inventory
        Action actInventory = () => InventoryItem.Create(InventoryItemId.New(), emptyTenant, "SKU-X", WarehouseId.New(), 10);
        actInventory.Should().Throw<ArgumentException>().WithMessage("*TenantId*");

        // Accounting
        Action actAccounting = () => JournalEntry.Create(JournalEntryId.New(), emptyTenant, "REF-FAIL");
        actAccounting.Should().Throw<ArgumentException>().WithMessage("*TenantId*");

        // Identity
        Action actIdentity = () => User.Register(UserId.New(), new TenantId(emptyTenant), "test@example.com", "user");
        actIdentity.Should().Throw<ArgumentException>().WithMessage("*TenantId*");
    }

    [Fact]
    public void IdentityUserLockout_AcrossDistinctTenants_OperatesIndependently()
    {
        var tenantA = TenantId.New();
        var tenantB = TenantId.New();

        var userA = User.Register(UserId.New(), tenantA, "alice@tenanta.com", "alice");
        var userB = User.Register(UserId.New(), tenantB, "bob@tenantb.com", "bob");

        // User A reaches max failed attempts (5)
        for (var i = 0; i < 5; i++)
        {
            userA.RecordFailedLogin();
        }

        userA.IsLockedOut.Should().BeTrue();
        userA.FailedLoginAttempts.Should().Be(5);

        // User B in different tenant remains active and unlocked
        userB.IsLockedOut.Should().BeFalse();
        userB.FailedLoginAttempts.Should().Be(0);
    }

    [Fact]
    public void BoundedContextAggregates_AcrossSimulatedDomains_CarryTenantScopedAttribute()
    {
        var aggregateTypes = new[]
        {
            typeof(Order),
            typeof(PurchaseOrder),
            typeof(InventoryItem),
            typeof(JournalEntry),
            typeof(User)
        };

        foreach (var type in aggregateTypes)
        {
            var tenantAttr = type.GetCustomAttribute<TenantScopedAttribute>();
            tenantAttr.Should().NotBeNull($"Aggregate type {type.Name} must be marked with [TenantScoped]");
        }
    }

    [Fact]
    public void BoundedContextAggregates_AcrossSimulatedDomains_DeclareUniqueTableSchemas()
    {
        var schemas = new Dictionary<Type, string>
        {
            [typeof(Order)] = "sales",
            [typeof(PurchaseOrder)] = "purchases",
            [typeof(InventoryItem)] = "inventory",
            [typeof(JournalEntry)] = "accounting",
            [typeof(User)] = "identity"
        };

        foreach (var (type, expectedSchema) in schemas)
        {
            var tableAttr = type.GetCustomAttribute<TableAttribute>();
            tableAttr.Should().NotBeNull();
            tableAttr!.Schema.Should().Be(expectedSchema, $"Aggregate {type.Name} must belong to schema {expectedSchema}");
        }
    }
}
