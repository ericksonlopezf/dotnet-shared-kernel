// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Purchases;

public readonly record struct PurchaseOrderId(Guid Value) : IEquatable<PurchaseOrderId>
{
    public static PurchaseOrderId New() => new(Guid.NewGuid());
    public static PurchaseOrderId Empty => new(Guid.Empty);

    public override string ToString() => Value.ToString();

    public static implicit operator Guid(PurchaseOrderId id) => id.Value;
    public static explicit operator PurchaseOrderId(Guid value) => new(value);
}

public readonly record struct SupplierId(Guid Value) : IEquatable<SupplierId>
{
    public static SupplierId New() => new(Guid.NewGuid());
    public static SupplierId Empty => new(Guid.Empty);

    public override string ToString() => Value.ToString();
}

public enum PurchaseOrderStatus
{
    Draft = 0,
    Issued = 1,
    Received = 2,
    Voided = 3
}
