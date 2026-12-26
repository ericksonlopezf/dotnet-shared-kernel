// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.SharedKernel;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Purchases;

public sealed record PurchaseOrderDraftedDomainEvent(
    PurchaseOrderId PurchaseOrderId,
    Guid TenantId,
    SupplierId Supplier
) : DomainEvent;

public sealed record PurchaseOrderIssuedDomainEvent(
    PurchaseOrderId PurchaseOrderId,
    Guid TenantId,
    SupplierId Supplier,
    decimal TotalCost,
    int LineCount
) : DomainEvent;

public sealed record GoodsReceivedDomainEvent(
    PurchaseOrderId PurchaseOrderId,
    DateTimeOffset ReceivedAtUtc
) : DomainEvent;
