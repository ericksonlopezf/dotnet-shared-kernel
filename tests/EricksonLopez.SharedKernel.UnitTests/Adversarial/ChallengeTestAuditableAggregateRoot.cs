// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Events.Contracts;
using EricksonLopez.Events.Identifiers;

namespace EricksonLopez.SharedKernel.UnitTests.Adversarial;

public class ChallengeTestAuditableAggregateRoot : AuditableAggregateRoot<EventId>
{
    public ChallengeTestAuditableAggregateRoot(EventId id)
        : base(id)
    {
    }

    public ChallengeTestAuditableAggregateRoot(
        EventId id,
        DateTimeOffset createdAt,
        string? createdBy = null,
        DateTimeOffset? lastModifiedAt = null,
        string? lastModifiedBy = null)
        : base(id, createdAt, createdBy, lastModifiedAt, lastModifiedBy)
    {
    }

    public void TriggerRaiseDomainEvent(IDomainEvent domainEvent)
        => RaiseDomainEvent(domainEvent);

    public void TriggerMarkCreated(string? createdBy, DateTimeOffset createdAt)
        => MarkCreated(createdBy, createdAt);

    public void TriggerMarkUpdated(string? updatedBy, DateTimeOffset updatedAt)
        => MarkUpdated(updatedBy, updatedAt);

    public void TriggerMarkDeleted(string? deletedBy, DateTimeOffset deletedAt)
        => MarkDeleted(deletedBy, deletedAt);
}
