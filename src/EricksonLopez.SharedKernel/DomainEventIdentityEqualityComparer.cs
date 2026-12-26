// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using EricksonLopez.Events.Contracts;

namespace EricksonLopez.SharedKernel;

/// <summary>
/// Provides equality comparison for domain events based strictly on their unique identifier (<see cref="DomainEvent.Id"/>).
/// </summary>
public sealed class DomainEventIdentityEqualityComparer : IEqualityComparer<IDomainEvent>, IEqualityComparer<DomainEvent>
{
    /// <summary>
    /// Gets the singleton instance of the <see cref="DomainEventIdentityEqualityComparer"/>.
    /// </summary>
    public static DomainEventIdentityEqualityComparer Instance { get; } = new();

    /// <summary>
    /// Determines whether two <see cref="IDomainEvent"/> instances share the same unique identifier.
    /// </summary>
    /// <param name="x">The first domain event to compare.</param>
    /// <param name="y">The second domain event to compare.</param>
    /// <returns>
    /// <see langword="true"/> if both references are <see langword="null"/> or have equal <see cref="IEvent.Id"/> values;
    /// otherwise, <see langword="false"/>.
    /// </returns>
    public bool Equals(IDomainEvent? x, IDomainEvent? y)
    {
        if (ReferenceEquals(x, y)) return true;
        if (x is null || y is null) return false;
        return x.Id.Equals(y.Id);
    }

    /// <summary>
    /// Returns a hash code for the specified <see cref="IDomainEvent"/> based on its <see cref="IEvent.Id"/>.
    /// </summary>
    /// <param name="obj">The domain event for which to compute a hash code.</param>
    /// <returns>A hash code derived from the unique identifier of <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="obj"/> is <see langword="null"/>.</exception>
    public int GetHashCode(IDomainEvent obj)
    {
        ArgumentNullException.ThrowIfNull(obj);
        return obj.Id.GetHashCode();
    }

    /// <summary>
    /// Determines whether two <see cref="DomainEvent"/> instances share the same unique identifier.
    /// </summary>
    /// <param name="x">The first domain event to compare.</param>
    /// <param name="y">The second domain event to compare.</param>
    /// <returns>
    /// <see langword="true"/> if both references are <see langword="null"/> or have equal <see cref="DomainEvent.Id"/> values;
    /// otherwise, <see langword="false"/>.
    /// </returns>
    public bool Equals(DomainEvent? x, DomainEvent? y) => Equals((IDomainEvent?)x, (IDomainEvent?)y);

    /// <summary>
    /// Returns a hash code for the specified <see cref="DomainEvent"/> based on its <see cref="DomainEvent.Id"/>.
    /// </summary>
    /// <param name="obj">The domain event for which to compute a hash code.</param>
    /// <returns>A hash code derived from the unique identifier of <paramref name="obj"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="obj"/> is <see langword="null"/>.</exception>
    public int GetHashCode(DomainEvent obj) => GetHashCode((IDomainEvent)obj);
}
