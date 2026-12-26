// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using EricksonLopez.SharedKernel;

namespace EricksonLopez.SharedKernel.EntityFrameworkCore;



/// <summary>
/// Provides proxy-aware equality comparison for <see cref="Entity{TId}"/> instances in Entity Framework Core,
/// unwrapping dynamic proxies (such as Castle or EF Core change-tracking proxies) to their underlying domain entity types.
/// </summary>
/// <remarks>
/// Per ADR-015, proxy-transparent equality belongs strictly to the Infrastructure layer to preserve domain purity
/// and prevent ORM coupling in the Tier 0 SharedKernel domain primitives.
/// </remarks>
/// <typeparam name="TId">The strongly-typed identifier type.</typeparam>
public sealed class EntityEqualityComparer<TId> : IEqualityComparer<Entity<TId>>
    where TId : notnull, IEquatable<TId>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="EntityEqualityComparer{TId}"/> class.
    /// </summary>
    public EntityEqualityComparer()
    {
    }

    /// <summary>
    /// Determines whether two <see cref="Entity{TId}"/> instances have the same unproxied runtime type and equal identifiers.
    /// </summary>
    /// <param name="x">The first entity to compare.</param>
    /// <param name="y">The second entity to compare.</param>
    /// <returns>
    /// <see langword="true"/> if both references are identical or both are non-null with matching unproxied types and equal <see cref="Entity{TId}.Id"/> values;
    /// otherwise, <see langword="false"/>.
    /// </returns>
    public bool Equals(Entity<TId>? x, Entity<TId>? y)
    {
        if (ReferenceEquals(x, y))
            return true;

        if (x is null || y is null)
            return false;

        var xType = EntityEqualityComparer.GetUnproxiedType(x.GetType());
        var yType = EntityEqualityComparer.GetUnproxiedType(y.GetType());

        return xType == yType && EqualityComparer<TId>.Default.Equals(x.Id, y.Id);
    }

    /// <summary>
    /// Returns a hash code for the specified <see cref="Entity{TId}"/> based on its unproxied runtime type and identifier.
    /// </summary>
    /// <param name="obj">The entity for which to compute a hash code.</param>
    /// <returns>A hash code combining the unproxied runtime type and <see cref="Entity{TId}.Id"/> of <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="obj"/> is <see langword="null"/>.</exception>
    public int GetHashCode(Entity<TId> obj)
    {
        ArgumentNullException.ThrowIfNull(obj);
        var unproxiedType = EntityEqualityComparer.GetUnproxiedType(obj.GetType());
        return HashCode.Combine(unproxiedType, obj.Id);
    }
}
