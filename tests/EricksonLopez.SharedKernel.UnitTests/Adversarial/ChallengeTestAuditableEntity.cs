// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Events.Identifiers;

namespace EricksonLopez.SharedKernel.UnitTests.Adversarial;

public class ChallengeTestAuditableEntity : AuditableEntity<EventId>
{
    public ChallengeTestAuditableEntity(EventId id)
        : base(id)
    {
    }

    public ChallengeTestAuditableEntity(
        EventId id,
        DateTimeOffset createdAt,
        string? createdBy = null,
        DateTimeOffset? lastModifiedAt = null,
        string? lastModifiedBy = null)
        : base(id, createdAt, createdBy, lastModifiedAt, lastModifiedBy)
    {
    }

    public void TriggerMarkCreated(string? createdBy, DateTimeOffset createdAt)
        => MarkCreated(createdBy, createdAt);

    public void TriggerMarkCreated(Guid userId, DateTimeOffset createdAt)
        => MarkCreated(userId, createdAt);

    public void TriggerMarkUpdated(string? updatedBy, DateTimeOffset updatedAt)
        => MarkUpdated(updatedBy, updatedAt);

    public void TriggerMarkUpdated(Guid userId, DateTimeOffset updatedAt)
        => MarkUpdated(userId, updatedAt);

    public void TriggerMarkDeleted(string? deletedBy, DateTimeOffset deletedAt)
        => MarkDeleted(deletedBy, deletedAt);

    public void TriggerMarkDeleted(Guid userId, DateTimeOffset deletedAt)
        => MarkDeleted(userId, deletedAt);
}
