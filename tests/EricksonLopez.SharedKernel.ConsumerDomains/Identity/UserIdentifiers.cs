// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Identity;

public readonly record struct UserId(Guid Value) : IEquatable<UserId>
{
    public static UserId New() => new(Guid.NewGuid());
    public static UserId Empty => new(Guid.Empty);

    public override string ToString() => Value.ToString();

    public static implicit operator Guid(UserId id) => id.Value;
    public static explicit operator UserId(Guid value) => new(value);
}

public readonly record struct TenantId(Guid Value) : IEquatable<TenantId>
{
    public static TenantId New() => new(Guid.NewGuid());
    public static TenantId Empty => new(Guid.Empty);

    public override string ToString() => Value.ToString();

    public static implicit operator Guid(TenantId id) => id.Value;
    public static explicit operator TenantId(Guid value) => new(value);
}
