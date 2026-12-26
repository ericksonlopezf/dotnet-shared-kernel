// Copyright © Erickson Lopez. MIT License.

namespace EricksonLopez.SharedKernel.Persistence;

/// <summary>
/// Defines the type of audit data a property represents.
/// </summary>
public enum AuditFieldType
{
    /// <summary>
    /// Specifies that the property stores the timestamp when the record was created.
    /// </summary>
    CreatedAt,

    /// <summary>
    /// Specifies that the property stores the identifier of the user or system that created the record.
    /// </summary>
    CreatedBy,

    /// <summary>
    /// Specifies that the property stores the timestamp when the record was last modified.
    /// </summary>
    UpdatedAt,

    /// <summary>
    /// Specifies that the property stores the identifier of the user or system that last modified the record.
    /// </summary>
    UpdatedBy,

    /// <summary>
    /// Specifies that the property stores a concurrency row version or revision token.
    /// </summary>
    Version
}
