// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.SharedKernel;

/// <summary>
/// Defines temporal and actor audit metadata for entities and aggregate roots.
/// </summary>
public interface IAuditableEntity
{
    /// <summary>
    /// Gets the date and time when the entity was created.
    /// </summary>
    DateTimeOffset CreatedAt { get; }

    /// <summary>
    /// Gets the optional actor or user identifier that created the entity.
    /// </summary>
    string? CreatedBy { get; }

    /// <summary>
    /// Gets the date and time when the entity was last modified, if any.
    /// </summary>
    DateTimeOffset? LastModifiedAt { get; }

    /// <summary>
    /// Gets the optional actor or user identifier that last modified the entity, if any.
    /// </summary>
    string? LastModifiedBy { get; }
}
