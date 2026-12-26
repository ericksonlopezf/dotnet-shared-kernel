// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.Persistence;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Sales;

[Table("order_lines", Schema = "sales")]
public sealed class OrderLine : Entity<int>
{
    [Column("order_id")]
    public Guid OrderId { get; }

    [Column("sku")]
    public string Sku { get; }

    [Column("unit_price")]
    public decimal UnitPrice { get; }

    [Column("quantity")]
    public int Quantity { get; }

    public decimal Subtotal => UnitPrice * Quantity;

    public OrderLine(int lineId, Guid orderId, string sku, decimal unitPrice, int quantity)
        : base(lineId)
    {
        if (orderId == Guid.Empty)
            throw new ArgumentException("OrderId cannot be empty.", nameof(orderId));
        if (string.IsNullOrWhiteSpace(sku))
            throw new ArgumentException("SKU cannot be empty.", nameof(sku));
        if (unitPrice <= 0)
            throw new ArgumentOutOfRangeException(nameof(unitPrice), "UnitPrice must be positive.");
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be positive.");

        OrderId = orderId;
        Sku = sku.Trim().ToUpperInvariant();
        UnitPrice = unitPrice;
        Quantity = quantity;
    }
}
