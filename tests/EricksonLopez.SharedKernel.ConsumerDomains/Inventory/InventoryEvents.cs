// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.SharedKernel;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Inventory;

public sealed record InventoryItemCreatedDomainEvent(
    InventoryItemId ItemId,
    Guid TenantId,
    string Sku,
    WarehouseId Warehouse,
    int InitialStock
) : DomainEvent;

public sealed record StockReservedDomainEvent(
    InventoryItemId ItemId,
    string Sku,
    int QuantityReserved,
    Guid CorrelationId
) : DomainEvent;

public sealed record InventoryLowStockDomainEvent(
    InventoryItemId ItemId,
    string Sku,
    int RemainingAvailable,
    int ReorderThreshold
) : DomainEvent;

public sealed record StockDeductedDomainEvent(
    InventoryItemId ItemId,
    string Sku,
    int QuantityDeducted
) : DomainEvent;

public sealed record StockReplenishedDomainEvent(
    InventoryItemId ItemId,
    string Sku,
    int QuantityAdded,
    int NewQuantityOnHand
) : DomainEvent;
