// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.SharedKernel;

/// <summary>
/// Defines the non-generic contract for Guid-backed strongly-typed domain entity identifiers.
/// </summary>
public interface IEntityId
{
    /// <summary>
    /// Gets the underlying <see cref="Guid"/> value of the identifier.
    /// </summary>
    Guid Value { get; }

    /// <summary>
    /// Gets a value indicating whether the identifier is empty (<see cref="Guid.Empty"/>).
    /// </summary>
    bool IsEmpty => Value == Guid.Empty;

    /// <summary>
    /// Gets a value indicating whether the identifier equals the default uninitialized value (<see cref="Guid.Empty"/>).
    /// </summary>
    bool IsDefault => Value == Guid.Empty;
}
