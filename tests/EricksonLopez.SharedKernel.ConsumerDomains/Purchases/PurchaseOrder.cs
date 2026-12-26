// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.Persistence;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Purchases;

[Table("purchase_orders", Schema = "purchases")]
[TenantScoped]
public sealed class PurchaseOrder : AggregateRoot<PurchaseOrderId>
{
    private readonly List<PurchaseOrderLine> _lines = [];

    [Column("tenant_id")]
    public Guid TenantId { get; }

    [Column("supplier_id")]
    public SupplierId Supplier { get; }

    [Column("status")]
    public PurchaseOrderStatus Status { get; private set; }

    [Column("created_at")]
    [Audit(AuditFieldType.CreatedAt)]
    public DateTimeOffset CreatedAt { get; }

    public IReadOnlyList<PurchaseOrderLine> Lines => _lines.AsReadOnly();

    public decimal TotalCost => _lines.Sum(l => l.Subtotal);

    private PurchaseOrder(PurchaseOrderId id, Guid tenantId, SupplierId supplier, DateTimeOffset createdAt)
        : base(id)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("TenantId cannot be empty.", nameof(tenantId));
        if (supplier.Value == Guid.Empty)
            throw new ArgumentException("Supplier cannot be empty.", nameof(supplier));

        TenantId = tenantId;
        Supplier = supplier;
        Status = PurchaseOrderStatus.Draft;
        CreatedAt = createdAt;
    }

    public static PurchaseOrder Create(PurchaseOrderId id, Guid tenantId, SupplierId supplier, DateTimeOffset? createdAt = null)
    {
        var timestamp = createdAt ?? OperationTimeContext.CurrentOrUtcNow();
        var po = new PurchaseOrder(id, tenantId, supplier, timestamp);
        po.RaiseDomainEvent(new PurchaseOrderDraftedDomainEvent(id, tenantId, supplier));
        return po;
    }

    public void AddLine(string itemCode, decimal unitCost, int quantity)
    {
        if (Status != PurchaseOrderStatus.Draft)
            throw new InvalidOperationException($"Cannot add lines to purchase order in {Status} status.");

        var lineId = _lines.Count + 1;
        var line = new PurchaseOrderLine(lineId, Id.Value, itemCode, unitCost, quantity);
        _lines.Add(line);
    }

    public void Issue()
    {
        if (Status != PurchaseOrderStatus.Draft)
            throw new InvalidOperationException($"Cannot issue purchase order in {Status} status.");

        if (_lines.Count == 0)
            throw new InvalidOperationException("Cannot issue an empty purchase order.");

        Status = PurchaseOrderStatus.Issued;
        RaiseDomainEvent(new PurchaseOrderIssuedDomainEvent(Id, TenantId, Supplier, TotalCost, _lines.Count));
    }

    public void ReceiveDelivery(DateTimeOffset? receivedAtUtc = null)
    {
        if (Status != PurchaseOrderStatus.Issued)
            throw new InvalidOperationException($"Cannot receive goods for purchase order in {Status} status.");

        Status = PurchaseOrderStatus.Received;
        var timestamp = receivedAtUtc ?? OperationTimeContext.CurrentOrUtcNow();
        RaiseDomainEvent(new GoodsReceivedDomainEvent(Id, timestamp));
    }

    public void Void(string reason)
    {
        if (Status == PurchaseOrderStatus.Received)
            throw new InvalidOperationException("Cannot void a received purchase order.");
        if (Status == PurchaseOrderStatus.Voided)
            return;

        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Reason must be specified to void.", nameof(reason));

        Status = PurchaseOrderStatus.Voided;
    }
}
