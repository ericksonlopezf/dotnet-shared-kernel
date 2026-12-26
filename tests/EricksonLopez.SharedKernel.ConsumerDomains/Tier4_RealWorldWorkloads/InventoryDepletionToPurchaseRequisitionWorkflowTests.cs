// Copyright © Erickson Lopez. MIT License.
using System;
using System.Linq;
using AwesomeAssertions;
using EricksonLopez.SharedKernel.ConsumerDomains.Inventory;
using EricksonLopez.SharedKernel.ConsumerDomains.Purchases;
using Xunit;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Tests.Tier4_RealWorldWorkloads;

public sealed class InventoryDepletionToPurchaseRequisitionWorkflowTests
{
    [Fact]
    public void ReceiveLowStockEvent_WhenThresholdReached_CreatesAndIssuesPurchaseOrder()
    {
        var tenantId = Guid.NewGuid();
        var supplierId = SupplierId.New();
        const string sku = "GPU-RTX-5090";

        // 1. Inventory dips below threshold
        var inventory = InventoryItem.Create(InventoryItemId.New(), tenantId, sku, WarehouseId.New(), initialStock: 5, reorderThreshold: 3);
        inventory.DrainDomainEvents();

        inventory.ReserveStock(3, Guid.NewGuid());
        var lowStockEvt = inventory.DrainDomainEvents().OfType<InventoryLowStockDomainEvent>().Single();

        // 2. Purchases context responds to LowStock event
        var po = PurchaseOrder.Create(PurchaseOrderId.New(), tenantId, supplierId);
        po.AddLine(lowStockEvt.Sku, unitCost: 1200.00m, quantity: 10);
        po.Issue();

        po.Status.Should().Be(PurchaseOrderStatus.Issued);
        po.TotalCost.Should().Be(12000.00m);

        var poEvents = po.DrainDomainEvents();
        var issuedEvt = poEvents.OfType<PurchaseOrderIssuedDomainEvent>().Single();
        issuedEvt.TotalCost.Should().Be(12000.00m);
        issuedEvt.LineCount.Should().Be(1);
    }

    [Fact]
    public void RecordDeliveryReceipt_ForIssuedPurchaseOrder_ReplenishesOnHandQuantity()
    {
        var tenantId = Guid.NewGuid();
        var inventory = InventoryItem.Create(InventoryItemId.New(), tenantId, "ROUTER-WIFI7", WarehouseId.New(), initialStock: 2);
        inventory.DrainDomainEvents();

        var po = PurchaseOrder.Create(PurchaseOrderId.New(), tenantId, SupplierId.New());
        po.AddLine("ROUTER-WIFI7", 150m, 20);
        po.Issue();
        po.DrainDomainEvents();

        // Goods arrive at warehouse
        po.ReceiveDelivery();
        var deliveryEvent = po.DrainDomainEvents().OfType<GoodsReceivedDomainEvent>().Single();

        // Inventory restocked based on receipt
        inventory.Restock(20);

        inventory.QuantityOnHand.Should().Be(22);
        inventory.AvailableQuantity.Should().Be(22);

        var replenishEvt = inventory.DrainDomainEvents().OfType<StockReplenishedDomainEvent>().Single();
        replenishEvt.QuantityAdded.Should().Be(20);
        replenishEvt.NewQuantityOnHand.Should().Be(22);
    }

    [Fact]
    public void RecordDeliveryReceipt_OnVoidedPurchaseOrder_ThrowsInvalidOperationException()
    {
        var po = PurchaseOrder.Create(PurchaseOrderId.New(), Guid.NewGuid(), SupplierId.New());
        po.AddLine("CABLE-CAT6", 10m, 50);
        po.Void("Supplier out of stock");

        po.Status.Should().Be(PurchaseOrderStatus.Voided);

        Action act = () => po.ReceiveDelivery();
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Cannot receive goods*");
    }

    [Fact]
    public void PurchaseOrder_WithNonPositivePriceOrQuantity_ThrowsArgumentException()
    {
        var po = PurchaseOrder.Create(PurchaseOrderId.New(), Guid.NewGuid(), SupplierId.New());

        Action actNegativeCost = () => po.AddLine("ITEM-A", -50m, 1);
        actNegativeCost.Should().Throw<ArgumentOutOfRangeException>();

        Action actZeroQuantity = () => po.AddLine("ITEM-B", 50m, 0);
        actZeroQuantity.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void IssuePurchaseOrder_WhenEmpty_ThrowsInvalidOperationException()
    {
        var po = PurchaseOrder.Create(PurchaseOrderId.New(), Guid.NewGuid(), SupplierId.New());

        Action act = () => po.Issue();
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Cannot issue an empty purchase order*");
    }
}
