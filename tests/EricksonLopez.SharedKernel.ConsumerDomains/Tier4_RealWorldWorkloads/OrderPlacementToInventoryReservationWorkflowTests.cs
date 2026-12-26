// Copyright © Erickson Lopez. MIT License.
using System;
using System.Linq;
using AwesomeAssertions;
using EricksonLopez.SharedKernel.ConsumerDomains.Inventory;
using EricksonLopez.SharedKernel.ConsumerDomains.Sales;
using Xunit;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Tests.Tier4_RealWorldWorkloads;

public sealed class OrderPlacementToInventoryReservationWorkflowTests
{
    [Fact]
    public void HappyPath_OrderPlaced_TriggersInventoryReservationSuccessfully()
    {
        var tenantId = Guid.NewGuid();
        var warehouseId = WarehouseId.New();
        const string sku = "LAPTOP-PRO-16";

        // 1. Initial inventory setup
        var inventory = InventoryItem.Create(InventoryItemId.New(), tenantId, sku, warehouseId, initialStock: 20, reorderThreshold: 5);
        inventory.DrainDomainEvents(); // Clean setup events

        // 2. Sales order placed
        var order = Order.Create(OrderId.New(), tenantId, CustomerReference.New());
        order.AddLine(sku, 1499.00m, quantity: 2);
        order.Confirm();

        var orderEvents = order.DrainDomainEvents();
        var placedEvent = orderEvents.OfType<OrderPlacedDomainEvent>().Single();

        // 3. Inventory reaction to domain event
        inventory.ReserveStock(2, placedEvent.OrderId.Value);

        var inventoryEvents = inventory.DrainDomainEvents();
        var reservedEvent = inventoryEvents.OfType<StockReservedDomainEvent>().Single();

        reservedEvent.QuantityReserved.Should().Be(2);
        reservedEvent.CorrelationId.Should().Be(placedEvent.OrderId.Value);
        inventory.AvailableQuantity.Should().Be(18);
        inventory.QuantityOnHand.Should().Be(20);
    }

    [Fact]
    public void InsufficientInventory_WhenOrderPlaced_RejectsReservationAndPreservesStock()
    {
        var tenantId = Guid.NewGuid();
        var warehouseId = WarehouseId.New();
        const string sku = "DESK-CHAIR";

        var inventory = InventoryItem.Create(InventoryItemId.New(), tenantId, sku, warehouseId, initialStock: 1);
        inventory.DrainDomainEvents();

        var order = Order.Create(OrderId.New(), tenantId, CustomerReference.New());
        order.AddLine(sku, 250m, quantity: 5); // Requests 5, only 1 available!
        order.Confirm();

        var placedEvent = order.DrainDomainEvents().OfType<OrderPlacedDomainEvent>().Single();

        // Inventory reservation attempt throws domain exception
        Action act = () => inventory.ReserveStock(5, placedEvent.OrderId.Value);
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Insufficient stock*");

        // Inventory state remains completely intact
        inventory.AvailableQuantity.Should().Be(1);
        inventory.QuantityOnHand.Should().Be(1);
        inventory.PendingDomainEventsCount.Should().Be(0);
    }

    [Fact]
    public void ReserveInventory_WhenReorderThresholdReached_EmitsLowStockDomainEvent()
    {
        var tenantId = Guid.NewGuid();
        var warehouseId = WarehouseId.New();
        const string sku = "SSD-2TB";

        // Initial stock 10, threshold 5
        var inventory = InventoryItem.Create(InventoryItemId.New(), tenantId, sku, warehouseId, initialStock: 10, reorderThreshold: 5);
        inventory.DrainDomainEvents();

        // Reserve 6 units -> available drops to 4 (below threshold 5!)
        inventory.ReserveStock(6, Guid.NewGuid());

        var events = inventory.DrainDomainEvents();
        events.Count.Should().Be(2);

        var reservedEvt = events.OfType<StockReservedDomainEvent>().Single();
        var lowStockEvt = events.OfType<InventoryLowStockDomainEvent>().Single();

        lowStockEvt.RemainingAvailable.Should().Be(4);
        lowStockEvt.ReorderThreshold.Should().Be(5);
    }

    [Fact]
    public void CancelOrder_WithReservedInventory_ReleasesReservationAccurately()
    {
        var tenantId = Guid.NewGuid();
        var warehouseId = WarehouseId.New();
        const string sku = "MONITOR-4K";

        var inventory = InventoryItem.Create(InventoryItemId.New(), tenantId, sku, warehouseId, initialStock: 10);
        inventory.DrainDomainEvents();

        var order = Order.Create(OrderId.New(), tenantId, CustomerReference.New());
        order.AddLine(sku, 399m, quantity: 3);
        order.Confirm();

        var correlationId = order.Id.Value;
        inventory.ReserveStock(3, correlationId);
        inventory.AvailableQuantity.Should().Be(7);

        // Customer cancels order
        order.Cancel("Customer changed mind");
        var cancelEvent = order.DrainDomainEvents().OfType<OrderCancelledDomainEvent>().Single();
        cancelEvent.Reason.Should().Be("Customer changed mind");

        // Inventory handler releases reservation
        inventory.ReleaseReservation(correlationId);
        inventory.AvailableQuantity.Should().Be(10);
        inventory.Allocations.Should().BeEmpty();
    }

    [Fact]
    public void FulfillOrder_WithReservedInventory_DeductsStockAndClearsReservation()
    {
        var tenantId = Guid.NewGuid();
        var warehouseId = WarehouseId.New();
        const string sku = "KEYBOARD-MECH";

        var inventory = InventoryItem.Create(InventoryItemId.New(), tenantId, sku, warehouseId, initialStock: 15);
        inventory.DrainDomainEvents();

        var correlationId = Guid.NewGuid();
        inventory.ReserveStock(4, correlationId);
        inventory.DrainDomainEvents();

        // Shipping confirmation triggers deduction
        inventory.ConfirmDeduction(correlationId);

        inventory.QuantityOnHand.Should().Be(11);
        inventory.AvailableQuantity.Should().Be(11);
        inventory.Allocations.Should().BeEmpty();

        var events = inventory.DrainDomainEvents();
        var deductedEvt = events.OfType<StockDeductedDomainEvent>().Single();
        deductedEvt.QuantityDeducted.Should().Be(4);
    }
}
