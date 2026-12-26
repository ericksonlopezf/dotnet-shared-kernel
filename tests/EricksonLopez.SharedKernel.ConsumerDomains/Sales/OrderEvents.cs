// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.SharedKernel;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Sales;

public sealed record OrderDraftCreatedDomainEvent(
    OrderId OrderId,
    Guid TenantId,
    CustomerReference Customer
) : DomainEvent;

public sealed record OrderPlacedDomainEvent(
    OrderId OrderId,
    Guid TenantId,
    CustomerReference Customer,
    decimal TotalAmount,
    int LineCount
) : DomainEvent;

public sealed record OrderCancelledDomainEvent(
    OrderId OrderId,
    string Reason
) : DomainEvent;
