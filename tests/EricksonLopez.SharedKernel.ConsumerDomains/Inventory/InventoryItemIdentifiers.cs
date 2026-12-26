// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Inventory;

public readonly record struct InventoryItemId(Guid Value) : IEquatable<InventoryItemId>
{
    public static InventoryItemId New() => new(Guid.NewGuid());
    public static InventoryItemId Empty => new(Guid.Empty);

    public override string ToString() => Value.ToString();

    public static implicit operator Guid(InventoryItemId id) => id.Value;
    public static explicit operator InventoryItemId(Guid value) => new(value);
}

public readonly record struct WarehouseId(Guid Value) : IEquatable<WarehouseId>
{
    public static WarehouseId New() => new(Guid.NewGuid());
    public static WarehouseId Empty => new(Guid.Empty);

    public override string ToString() => Value.ToString();
}
