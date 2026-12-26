// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.Persistence;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Inventory;

[Table("stock_allocations", Schema = "inventory")]
public sealed class StockAllocation : Entity<Guid>
{
    [Column("item_id")]
    public Guid ItemId { get; }

    [Column("quantity")]
    public int Quantity { get; }

    [Column("correlation_id")]
    public Guid CorrelationId { get; }

    [Column("allocated_at")]
    [Audit(AuditFieldType.CreatedAt)]
    public DateTimeOffset AllocatedAt { get; }

    public StockAllocation(Guid id, Guid itemId, int quantity, Guid correlationId, DateTimeOffset? allocatedAt = null)
        : base(id)
    {
        if (itemId == Guid.Empty)
            throw new ArgumentException("ItemId cannot be empty.", nameof(itemId));
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be positive.");
        if (correlationId == Guid.Empty)
            throw new ArgumentException("CorrelationId cannot be empty.", nameof(correlationId));

        ItemId = itemId;
        Quantity = quantity;
        CorrelationId = correlationId;
        AllocatedAt = allocatedAt ?? OperationTimeContext.CurrentOrUtcNow();
    }
}
