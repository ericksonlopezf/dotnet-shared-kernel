// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.SharedKernel;

/// <summary>
/// Represents an abstract base class for domain entities that track temporal and actor audit metadata.
/// </summary>
/// <remarks>
/// Per ADR-020 and ADR-023, core <see cref="Entity{TId}"/> omits mandatory auditing and soft-delete fields;
/// this class is an optional convenience base for consumers that opt into built-in audit and soft-delete tracking.
/// Callers invoking <see cref="SetCreated"/>, <see cref="SetModified"/>, or <see cref="SetDeleted"/> are responsible for
/// supplying normalized UTC timestamps (for example via <see cref="OperationTimeContext.CurrentOrUtcNow"/> or <see cref="TimeProvider.GetUtcNow"/>).
/// </remarks>
/// <typeparam name="TId">The strongly-typed identifier type of the entity.</typeparam>
public abstract class AuditableEntity<TId> : Entity<TId>, IAuditableEntity
    where TId : notnull, IEquatable<TId>
{
    /// <inheritdoc />
    public DateTimeOffset CreatedAt { get; protected set; }

    /// <inheritdoc />
    public string? CreatedBy { get; protected set; }

    /// <inheritdoc />
    public DateTimeOffset? LastModifiedAt { get; protected set; }

    /// <inheritdoc />
    public string? LastModifiedBy { get; protected set; }

    /// <summary>
    /// Gets the date and time when the entity was last modified (alias for <see cref="LastModifiedAt"/>).
    /// </summary>
    public DateTimeOffset? UpdatedAt => LastModifiedAt;

    /// <summary>
    /// Gets the optional actor or user identifier that last modified the entity (alias for <see cref="LastModifiedBy"/>).
    /// </summary>
    public string? UpdatedBy => LastModifiedBy;

    /// <summary>
    /// Gets the date and time when the entity was soft-deleted, if applicable.
    /// </summary>
    public DateTimeOffset? DeletedAt { get; protected set; }

    /// <summary>
    /// Gets the optional actor or user identifier that soft-deleted the entity, if applicable.
    /// </summary>
    public string? DeletedBy { get; protected set; }

    /// <summary>
    /// Gets a value indicating whether the entity has been soft-deleted.
    /// </summary>
    public bool IsDeleted => DeletedAt.HasValue;

    /// <summary>
    /// Initializes a new instance of the <see cref="AuditableEntity{TId}"/> class for frameworks, ORMs, and object initializers.
    /// </summary>
    protected AuditableEntity()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="AuditableEntity{TId}"/> class with the specified identifier.
    /// </summary>
    /// <param name="id">The unique identifier of the entity.</param>
    protected AuditableEntity(TId id)
        : base(id)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="AuditableEntity{TId}"/> class with a GUID creator identifier and creation timestamp.
    /// </summary>
    /// <param name="id">The unique identifier of the entity.</param>
    /// <param name="createdBy">The creator user GUID.</param>
    /// <param name="createdAt">The timestamp when the entity was created.</param>
    protected AuditableEntity(TId id, Guid createdBy, DateTimeOffset createdAt)
        : this(id, createdAt, createdBy.ToString())
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="AuditableEntity{TId}"/> class with full audit metadata.
    /// </summary>
    /// <param name="id">The unique identifier of the entity.</param>
    /// <param name="createdAt">The timestamp when the entity was created.</param>
    /// <param name="createdBy">The optional user or system identifier that created the entity.</param>
    /// <param name="lastModifiedAt">The optional timestamp when the entity was last modified.</param>
    /// <param name="lastModifiedBy">The optional user or system identifier that last modified the entity.</param>
    protected AuditableEntity(
        TId id,
        DateTimeOffset createdAt,
        string? createdBy = null,
        DateTimeOffset? lastModifiedAt = null,
        string? lastModifiedBy = null)
        : base(id)
    {
        CreatedAt = createdAt;
        CreatedBy = createdBy;
        LastModifiedAt = lastModifiedAt;
        LastModifiedBy = lastModifiedBy;
    }

    /// <summary>
    /// Sets the creation audit metadata for this entity.
    /// </summary>
    /// <param name="createdAt">The timestamp when the entity was created.</param>
    /// <param name="createdBy">The optional user or system identifier that created the entity.</param>
    public void SetCreated(DateTimeOffset createdAt, string? createdBy = null)
    {
        CreatedAt = createdAt;
        CreatedBy = createdBy;
    }

    /// <summary>
    /// Sets the modification audit metadata for this entity.
    /// </summary>
    /// <param name="lastModifiedAt">The timestamp when the entity was modified.</param>
    /// <param name="lastModifiedBy">The optional user or system identifier that modified the entity.</param>
    public void SetModified(DateTimeOffset lastModifiedAt, string? lastModifiedBy = null)
    {
        LastModifiedAt = lastModifiedAt;
        LastModifiedBy = lastModifiedBy;
    }

    /// <summary>
    /// Sets the soft-deletion audit metadata for this entity.
    /// </summary>
    /// <param name="deletedAt">The timestamp when the entity was deleted.</param>
    /// <param name="deletedBy">The optional user or system identifier that deleted the entity.</param>
    public void SetDeleted(DateTimeOffset deletedAt, string? deletedBy = null)
    {
        DeletedAt = deletedAt;
        DeletedBy = deletedBy;
    }

    /// <summary>
    /// Marks the entity as created with the specified actor and timestamp.
    /// </summary>
    /// <param name="createdBy">The creator identifier.</param>
    /// <param name="createdAt">The creation timestamp.</param>
    protected void MarkCreated(string? createdBy, DateTimeOffset createdAt)
        => SetCreated(createdAt, createdBy);

    /// <summary>
    /// Marks the entity as updated with the specified actor and timestamp.
    /// </summary>
    /// <param name="updatedBy">The modifier identifier.</param>
    /// <param name="updatedAt">The modification timestamp.</param>
    protected void MarkUpdated(string? updatedBy, DateTimeOffset updatedAt)
        => SetModified(updatedAt, updatedBy);

    /// <summary>
    /// Marks the entity as soft-deleted with the specified actor and timestamp.
    /// </summary>
    /// <param name="deletedBy">The deleter identifier.</param>
    /// <param name="deletedAt">The deletion timestamp.</param>
    protected void MarkDeleted(string? deletedBy, DateTimeOffset deletedAt)
        => SetDeleted(deletedAt, deletedBy);

    /// <summary>
    /// Marks the entity as created with a GUID actor identifier and timestamp.
    /// </summary>
    /// <param name="userId">The creator user GUID.</param>
    /// <param name="timestamp">The creation timestamp.</param>
    protected void MarkCreated(Guid userId, DateTimeOffset timestamp)
        => SetCreated(timestamp, userId.ToString());

    /// <summary>
    /// Marks the entity as updated with a GUID actor identifier and timestamp.
    /// </summary>
    /// <param name="userId">The modifier user GUID.</param>
    /// <param name="timestamp">The modification timestamp.</param>
    protected void MarkUpdated(Guid userId, DateTimeOffset timestamp)
        => SetModified(timestamp, userId.ToString());

    /// <summary>
    /// Marks the entity as soft-deleted with a GUID actor identifier and timestamp.
    /// </summary>
    /// <param name="userId">The deleter user GUID.</param>
    /// <param name="timestamp">The deletion timestamp.</param>
    protected void MarkDeleted(Guid userId, DateTimeOffset timestamp)
        => SetDeleted(timestamp, userId.ToString());

    /// <summary>
    /// Marks the entity as updated with a GUID actor identifier and timestamp.
    /// </summary>
    /// <param name="updatedBy">The modifier user GUID.</param>
    /// <param name="updatedAt">The modification timestamp.</param>
    public void MarkAsUpdated(Guid updatedBy, DateTimeOffset updatedAt)
        => SetModified(updatedAt, updatedBy.ToString());

    /// <summary>
    /// Marks the entity as updated with the specified actor and timestamp.
    /// </summary>
    /// <param name="updatedBy">The modifier identifier.</param>
    /// <param name="updatedAt">The modification timestamp.</param>
    public void MarkAsUpdated(string? updatedBy, DateTimeOffset updatedAt)
        => SetModified(updatedAt, updatedBy);

    /// <summary>
    /// Marks the entity as soft-deleted with a GUID actor identifier and timestamp.
    /// </summary>
    /// <param name="deletedBy">The deleter user GUID.</param>
    /// <param name="deletedAt">The deletion timestamp.</param>
    public void MarkAsDeleted(Guid deletedBy, DateTimeOffset deletedAt)
        => SetDeleted(deletedAt, deletedBy.ToString());

    /// <summary>
    /// Marks the entity as soft-deleted with the specified actor and timestamp.
    /// </summary>
    /// <param name="deletedBy">The deleter identifier.</param>
    /// <param name="deletedAt">The deletion timestamp.</param>
    public void MarkAsDeleted(string? deletedBy, DateTimeOffset deletedAt)
        => SetDeleted(deletedAt, deletedBy);
}
