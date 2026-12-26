// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Sales;

public readonly record struct OrderId(Guid Value) : IEquatable<OrderId>
{
    public static OrderId New() => new(Guid.NewGuid());
    public static OrderId Empty => new(Guid.Empty);

    public override string ToString() => Value.ToString();

    public static implicit operator Guid(OrderId id) => id.Value;
    public static explicit operator OrderId(Guid value) => new(value);
}

public readonly record struct CustomerReference(Guid Value) : IEquatable<CustomerReference>
{
    public static CustomerReference New() => new(Guid.NewGuid());
    public static CustomerReference Empty => new(Guid.Empty);

    public override string ToString() => Value.ToString();
}

public enum OrderStatus
{
    Draft = 0,
    Confirmed = 1,
    Shipped = 2,
    Cancelled = 3
}
