// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.Persistence;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Inventory;

[Table("inventory_items", Schema = "inventory")]
[TenantScoped]
public sealed class InventoryItem : AggregateRoot<InventoryItemId>
{
    private readonly List<StockAllocation> _allocations = [];

    [Column("tenant_id")]
    public Guid TenantId { get; }

    [Column("sku")]
    public string Sku { get; }

    [Column("warehouse_id")]
    public WarehouseId Warehouse { get; }

    [Column("quantity_on_hand")]
    public int QuantityOnHand { get; private set; }

    [Column("quantity_reserved")]
    public int QuantityReserved => _allocations.Sum(a => a.Quantity);

    public int AvailableQuantity => QuantityOnHand - QuantityReserved;

    [Column("reorder_threshold")]
    public int ReorderThreshold { get; }

    public IReadOnlyList<StockAllocation> Allocations => _allocations.AsReadOnly();

    private InventoryItem(
        InventoryItemId id,
        Guid tenantId,
        string sku,
        WarehouseId warehouse,
        int initialStock,
        int reorderThreshold)
        : base(id)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("TenantId cannot be empty.", nameof(tenantId));
        if (string.IsNullOrWhiteSpace(sku))
            throw new ArgumentException("SKU cannot be empty.", nameof(sku));
        if (warehouse.Value == Guid.Empty)
            throw new ArgumentException("Warehouse cannot be empty.", nameof(warehouse));
        if (initialStock < 0)
            throw new ArgumentOutOfRangeException(nameof(initialStock), "Initial stock cannot be negative.");
        if (reorderThreshold < 0)
            throw new ArgumentOutOfRangeException(nameof(reorderThreshold), "Reorder threshold cannot be negative.");

        TenantId = tenantId;
        Sku = sku.Trim().ToUpperInvariant();
        Warehouse = warehouse;
        QuantityOnHand = initialStock;
        ReorderThreshold = reorderThreshold;
    }

    public static InventoryItem Create(
        InventoryItemId id,
        Guid tenantId,
        string sku,
        WarehouseId warehouse,
        int initialStock,
        int reorderThreshold = 5)
    {
        var item = new InventoryItem(id, tenantId, sku, warehouse, initialStock, reorderThreshold);
        item.RaiseDomainEvent(new InventoryItemCreatedDomainEvent(id, tenantId, item.Sku, warehouse, initialStock));
        return item;
    }

    public void ReserveStock(int quantity, Guid correlationId)
    {
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Reservation quantity must be positive.");
        if (AvailableQuantity < quantity)
            throw new InvalidOperationException($"Insufficient stock for SKU {Sku}. Available: {AvailableQuantity}, Requested: {quantity}.");

        var allocation = new StockAllocation(Guid.NewGuid(), Id.Value, quantity, correlationId);
        _allocations.Add(allocation);

        RaiseDomainEvent(new StockReservedDomainEvent(Id, Sku, quantity, correlationId));

        if (AvailableQuantity <= ReorderThreshold)
        {
            RaiseDomainEvent(new InventoryLowStockDomainEvent(Id, Sku, AvailableQuantity, ReorderThreshold));
        }
    }

    public void ReleaseReservation(Guid correlationId)
    {
        var allocation = _allocations.FirstOrDefault(a => a.CorrelationId == correlationId);
        if (allocation is not null)
        {
            _allocations.Remove(allocation);
        }
    }

    public void ConfirmDeduction(Guid correlationId)
    {
        var allocation = _allocations.FirstOrDefault(a => a.CorrelationId == correlationId);
        if (allocation is null)
            throw new InvalidOperationException($"No active allocation found for correlation ID {correlationId}.");

        _allocations.Remove(allocation);
        QuantityOnHand -= allocation.Quantity;

        RaiseDomainEvent(new StockDeductedDomainEvent(Id, Sku, allocation.Quantity));
    }

    public void Restock(int quantity)
    {
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Restock quantity must be positive.");

        QuantityOnHand += quantity;
        RaiseDomainEvent(new StockReplenishedDomainEvent(Id, Sku, quantity, QuantityOnHand));
    }
}
