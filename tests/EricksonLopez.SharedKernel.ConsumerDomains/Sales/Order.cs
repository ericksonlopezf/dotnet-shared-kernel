// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.Persistence;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Sales;

[Table("orders", Schema = "sales")]
[TenantScoped]
public sealed class Order : AggregateRoot<OrderId>
{
    private readonly List<OrderLine> _lines = [];

    [Column("tenant_id")]
    public Guid TenantId { get; }

    [Column("customer_id")]
    public CustomerReference Customer { get; }

    [Column("status")]
    public OrderStatus Status { get; private set; }

    [Column("order_date")]
    [Audit(AuditFieldType.CreatedAt)]
    public DateTimeOffset OrderDate { get; }

    public IReadOnlyList<OrderLine> Lines => _lines.AsReadOnly();

    public decimal TotalAmount => _lines.Sum(l => l.Subtotal);

    private Order(OrderId id, Guid tenantId, CustomerReference customer, DateTimeOffset orderDate)
        : base(id)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("TenantId cannot be empty.", nameof(tenantId));
        if (customer.Value == Guid.Empty)
            throw new ArgumentException("Customer reference cannot be empty.", nameof(customer));

        TenantId = tenantId;
        Customer = customer;
        Status = OrderStatus.Draft;
        OrderDate = orderDate;
    }

    public static Order Create(OrderId id, Guid tenantId, CustomerReference customer, DateTimeOffset? orderDate = null)
    {
        var timestamp = orderDate ?? OperationTimeContext.CurrentOrUtcNow();
        var order = new Order(id, tenantId, customer, timestamp);
        order.RaiseDomainEvent(new OrderDraftCreatedDomainEvent(id, tenantId, customer));
        return order;
    }

    public void AddLine(string sku, decimal unitPrice, int quantity)
    {
        if (Status != OrderStatus.Draft)
            throw new InvalidOperationException($"Cannot add items to order in {Status} status.");

        var lineId = _lines.Count + 1;
        var line = new OrderLine(lineId, Id.Value, sku, unitPrice, quantity);
        _lines.Add(line);
    }

    public void Confirm()
    {
        if (Status != OrderStatus.Draft)
            throw new InvalidOperationException($"Cannot confirm order in {Status} status.");

        if (_lines.Count == 0)
            throw new InvalidOperationException("Cannot confirm an order with zero lines.");

        Status = OrderStatus.Confirmed;
        RaiseDomainEvent(new OrderPlacedDomainEvent(Id, TenantId, Customer, TotalAmount, _lines.Count));
    }

    public void Cancel(string reason)
    {
        if (Status == OrderStatus.Shipped)
            throw new InvalidOperationException("Cannot cancel an already shipped order.");
        if (Status == OrderStatus.Cancelled)
            return;

        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Cancellation reason must be provided.", nameof(reason));

        Status = OrderStatus.Cancelled;
        RaiseDomainEvent(new OrderCancelledDomainEvent(Id, reason.Trim()));
    }
}
