// Copyright © Erickson Lopez. MIT License.
using System;
using AwesomeAssertions;
using EricksonLopez.SharedKernel;
using Xunit;

namespace EricksonLopez.SharedKernel.UnitTests.Domain;

public class AuditableAggregateRootTests
{
    private readonly record struct InvoiceId(Guid Value);
    private sealed record InvoiceIssuedEvent : DomainEvent;

    private sealed class TestAuditableAggregateRoot : AuditableAggregateRoot<InvoiceId>
    {
        public TestAuditableAggregateRoot() : base() { }

        public TestAuditableAggregateRoot(InvoiceId id) : base(id) { }

        public TestAuditableAggregateRoot(InvoiceId id, Guid createdBy, DateTimeOffset createdAt)
            : base(id, createdBy, createdAt) { }

        public TestAuditableAggregateRoot(
            InvoiceId id,
            DateTimeOffset createdAt,
            string? createdBy = null,
            DateTimeOffset? lastModifiedAt = null,
            string? lastModifiedBy = null)
            : base(id, createdAt, createdBy, lastModifiedAt, lastModifiedBy) { }

        public void Issue()
        {
            RaiseDomainEvent(new InvoiceIssuedEvent());
            SetModified(DateTimeOffset.UtcNow, "system");
        }

        public void TouchCreated(string? user, DateTimeOffset timestamp) => MarkCreated(user, timestamp);
        public void TouchCreatedGuid(Guid userId, DateTimeOffset timestamp) => MarkCreated(userId, timestamp);
        public void TouchUpdated(string? user, DateTimeOffset timestamp) => MarkUpdated(user, timestamp);
        public void TouchUpdatedGuid(Guid userId, DateTimeOffset timestamp) => MarkUpdated(userId, timestamp);
        public void TouchDeleted(string? user, DateTimeOffset timestamp) => MarkDeleted(user, timestamp);
        public void TouchDeletedGuid(Guid userId, DateTimeOffset timestamp) => MarkDeleted(userId, timestamp);
    }

    [Fact]
    public void AuditableAggregateRoot_WhenConstructedAndMutated_IntegratesAuditAndDomainEvents()
    {
        var id = new InvoiceId(Guid.NewGuid());
        var root = new TestAuditableAggregateRoot(id);
        var now = DateTimeOffset.UtcNow;

        root.TouchCreated("admin", now);
        root.CreatedAt.Should().Be(now);
        root.CreatedBy.Should().Be("admin");

        root.DomainEvents.Should().BeEmpty();
        root.Issue();
        root.DomainEvents.Should().ContainSingle();
        root.LastModifiedBy.Should().Be("system");

        var drained = root.DrainDomainEvents();
        drained.Should().ContainSingle();
        root.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_Parameterless_InitializesDefaultState()
    {
        var root = new TestAuditableAggregateRoot();

        root.Id.Should().Be(default(InvoiceId));
        root.CreatedAt.Should().Be(default);
        root.CreatedBy.Should().BeNull();
        root.LastModifiedAt.Should().BeNull();
        root.LastModifiedBy.Should().BeNull();
        root.UpdatedAt.Should().BeNull();
        root.UpdatedBy.Should().BeNull();
        root.DeletedAt.Should().BeNull();
        root.DeletedBy.Should().BeNull();
        root.IsDeleted.Should().BeFalse();
        root.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_WithGuidCreatorAndFullAudit_PopulatesAllAuditPropertiesAndAliases()
    {
        var id = new InvoiceId(Guid.NewGuid());
        var creatorGuid = Guid.NewGuid();
        var createdAt = new DateTimeOffset(2026, 10, 1, 8, 0, 0, TimeSpan.Zero);
        var modifiedAt = createdAt.AddHours(2);

        var guidRoot = new TestAuditableAggregateRoot(id, creatorGuid, createdAt);
        guidRoot.Id.Should().Be(id);
        guidRoot.CreatedAt.Should().Be(createdAt);
        guidRoot.CreatedBy.Should().Be(creatorGuid.ToString());
        guidRoot.IsDeleted.Should().BeFalse();

        var fullRoot = new TestAuditableAggregateRoot(id, createdAt, "creator", modifiedAt, "modifier");
        fullRoot.Id.Should().Be(id);
        fullRoot.CreatedAt.Should().Be(createdAt);
        fullRoot.CreatedBy.Should().Be("creator");
        fullRoot.LastModifiedAt.Should().Be(modifiedAt);
        fullRoot.LastModifiedBy.Should().Be("modifier");
        fullRoot.UpdatedAt.Should().Be(modifiedAt);
        fullRoot.UpdatedBy.Should().Be("modifier");
    }

    [Fact]
    public void AuditMutators_AllOverloads_UpdateAuditAndSoftDeleteStateCorrectly()
    {
        var root = new TestAuditableAggregateRoot(new InvoiceId(Guid.NewGuid()));
        var t0 = new DateTimeOffset(2026, 10, 1, 9, 0, 0, TimeSpan.Zero);
        var creatorGuid = Guid.NewGuid();
        var updaterGuid = Guid.NewGuid();
        var deleterGuid = Guid.NewGuid();

        root.SetCreated(t0, "set-creator");
        root.CreatedAt.Should().Be(t0);
        root.CreatedBy.Should().Be("set-creator");

        root.TouchCreatedGuid(creatorGuid, t0.AddMinutes(1));
        root.CreatedAt.Should().Be(t0.AddMinutes(1));
        root.CreatedBy.Should().Be(creatorGuid.ToString());

        root.TouchUpdated("upd-str", t0.AddMinutes(2));
        root.LastModifiedAt.Should().Be(t0.AddMinutes(2));
        root.LastModifiedBy.Should().Be("upd-str");

        root.TouchUpdatedGuid(updaterGuid, t0.AddMinutes(3));
        root.UpdatedAt.Should().Be(t0.AddMinutes(3));
        root.UpdatedBy.Should().Be(updaterGuid.ToString());

        root.MarkAsUpdated("pub-upd-str", t0.AddMinutes(4));
        root.LastModifiedAt.Should().Be(t0.AddMinutes(4));
        root.LastModifiedBy.Should().Be("pub-upd-str");

        root.MarkAsUpdated(updaterGuid, t0.AddMinutes(5));
        root.LastModifiedAt.Should().Be(t0.AddMinutes(5));
        root.LastModifiedBy.Should().Be(updaterGuid.ToString());

        root.IsDeleted.Should().BeFalse();

        root.SetDeleted(t0.AddMinutes(6), "set-del");
        root.DeletedAt.Should().Be(t0.AddMinutes(6));
        root.DeletedBy.Should().Be("set-del");
        root.IsDeleted.Should().BeTrue();

        root.TouchDeleted("prot-del", t0.AddMinutes(7));
        root.DeletedAt.Should().Be(t0.AddMinutes(7));
        root.DeletedBy.Should().Be("prot-del");

        root.TouchDeletedGuid(deleterGuid, t0.AddMinutes(8));
        root.DeletedAt.Should().Be(t0.AddMinutes(8));
        root.DeletedBy.Should().Be(deleterGuid.ToString());

        root.MarkAsDeleted("pub-del-str", t0.AddMinutes(9));
        root.DeletedAt.Should().Be(t0.AddMinutes(9));
        root.DeletedBy.Should().Be("pub-del-str");

        root.MarkAsDeleted(deleterGuid, t0.AddMinutes(10));
        root.DeletedAt.Should().Be(t0.AddMinutes(10));
        root.DeletedBy.Should().Be(deleterGuid.ToString());
    }

    [Fact]
    public void DomainEvents_WhenRaisedRequeuedAndCleared_MaintainAggregateBuffer()
    {
        var root = new TestAuditableAggregateRoot(new InvoiceId(Guid.NewGuid()));
        root.Issue();
        var drained = root.DrainDomainEvents();
        drained.Should().ContainSingle();
        root.PendingDomainEventsCount.Should().Be(0);

        root.RequeueDomainEvents(drained);
        root.PendingDomainEventsCount.Should().Be(1);

        root.ClearDomainEvents();
        root.PendingDomainEventsCount.Should().Be(0);
    }
}
