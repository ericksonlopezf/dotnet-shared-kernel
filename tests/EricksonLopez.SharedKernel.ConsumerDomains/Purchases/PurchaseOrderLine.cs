// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.Persistence;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Purchases;

[Table("purchase_order_lines", Schema = "purchases")]
public sealed class PurchaseOrderLine : Entity<int>
{
    [Column("purchase_order_id")]
    public Guid PurchaseOrderId { get; }

    [Column("item_code")]
    public string ItemCode { get; }

    [Column("unit_cost")]
    public decimal UnitCost { get; }

    [Column("quantity_ordered")]
    public int QuantityOrdered { get; }

    public decimal Subtotal => UnitCost * QuantityOrdered;

    public PurchaseOrderLine(int lineId, Guid purchaseOrderId, string itemCode, decimal unitCost, int quantityOrdered)
        : base(lineId)
    {
        if (purchaseOrderId == Guid.Empty)
            throw new ArgumentException("PurchaseOrderId cannot be empty.", nameof(purchaseOrderId));
        if (string.IsNullOrWhiteSpace(itemCode))
            throw new ArgumentException("ItemCode cannot be empty.", nameof(itemCode));
        if (unitCost <= 0)
            throw new ArgumentOutOfRangeException(nameof(unitCost), "UnitCost must be positive.");
        if (quantityOrdered <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantityOrdered), "QuantityOrdered must be positive.");

        PurchaseOrderId = purchaseOrderId;
        ItemCode = itemCode.Trim().ToUpperInvariant();
        UnitCost = unitCost;
        QuantityOrdered = quantityOrdered;
    }
}
