// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.SharedKernel;

/// <summary>
/// Defines the generic contract for Guid-backed strongly-typed domain entity identifiers supporting zero-reflection instantiation.
/// </summary>
/// <typeparam name="TSelf">The strongly-typed identifier struct type.</typeparam>
public interface IEntityId<TSelf> : IEntityId, IParsable<TSelf>, IEquatable<TSelf>
    where TSelf : struct, IEntityId<TSelf>
{
    /// <summary>
    /// Creates an instance of <typeparamref name="TSelf"/> wrapping the specified <paramref name="value"/>.
    /// </summary>
    /// <param name="value">The underlying <see cref="Guid"/> value.</param>
    /// <returns>The strongly-typed identifier instance.</returns>
    static abstract TSelf Create(Guid value);
}
