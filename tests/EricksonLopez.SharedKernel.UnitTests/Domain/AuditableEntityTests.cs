// Copyright © Erickson Lopez. MIT License.
using System;
using AwesomeAssertions;
using EricksonLopez.SharedKernel;
using Xunit;

namespace EricksonLopez.SharedKernel.UnitTests.Domain;

public class AuditableEntityTests
{
    private readonly record struct OrderId(Guid Value);

    private sealed class TestAuditableEntity : AuditableEntity<OrderId>
    {
        public TestAuditableEntity() : base() { }

        public TestAuditableEntity(OrderId id) : base(id) { }

        public TestAuditableEntity(OrderId id, Guid createdBy, DateTimeOffset createdAt)
            : base(id, createdBy, createdAt) { }

        public TestAuditableEntity(
            OrderId id,
            DateTimeOffset createdAt,
            string? createdBy = null,
            DateTimeOffset? lastModifiedAt = null,
            string? lastModifiedBy = null)
            : base(id, createdAt, createdBy, lastModifiedAt, lastModifiedBy) { }

        public void TouchCreated(string createdBy, DateTimeOffset timestamp) => MarkCreated(createdBy, timestamp);
        public void TouchUpdated(string updatedBy, DateTimeOffset timestamp) => MarkUpdated(updatedBy, timestamp);
        public void TouchDeleted(string deletedBy, DateTimeOffset timestamp) => MarkDeleted(deletedBy, timestamp);
        public void TouchCreatedGuid(Guid userId, DateTimeOffset timestamp) => MarkCreated(userId, timestamp);
        public void TouchUpdatedGuid(Guid userId, DateTimeOffset timestamp) => MarkUpdated(userId, timestamp);
        public void TouchDeletedGuid(Guid userId, DateTimeOffset timestamp) => MarkDeleted(userId, timestamp);
    }

    [Fact]
    public void Constructor_WhenInvoked_SetsIdAndEmptyAuditFields()
    {
        var id = new OrderId(Guid.NewGuid());
        var entity = new TestAuditableEntity(id);

        entity.Id.Should().Be(id);
        entity.CreatedAt.Should().Be(default);
        entity.CreatedBy.Should().BeNull();
        entity.LastModifiedAt.Should().BeNull();
        entity.LastModifiedBy.Should().BeNull();
        entity.UpdatedAt.Should().BeNull();
        entity.UpdatedBy.Should().BeNull();
        entity.DeletedAt.Should().BeNull();
        entity.DeletedBy.Should().BeNull();
    }

    [Fact]
    public void Constructor_WithInitialAudit_PopulatesFields()
    {
        var id = new OrderId(Guid.NewGuid());
        var now = DateTimeOffset.UtcNow;
        var entity = new TestAuditableEntity(id, now, "creator-user");

        entity.Id.Should().Be(id);
        entity.CreatedAt.Should().Be(now);
        entity.CreatedBy.Should().Be("creator-user");
    }

    [Fact]
    public void MarkMethods_WhenInvoked_UpdateAuditFieldsCorrectly()
    {
        var id = new OrderId(Guid.NewGuid());
        var entity = new TestAuditableEntity(id);
        var t0 = DateTimeOffset.UtcNow;
        var t1 = t0.AddMinutes(5);
        var t2 = t0.AddMinutes(10);

        entity.TouchCreated("user-1", t0);
        entity.CreatedAt.Should().Be(t0);
        entity.CreatedBy.Should().Be("user-1");

        entity.TouchUpdated("user-2", t1);
        entity.LastModifiedAt.Should().Be(t1);
        entity.LastModifiedBy.Should().Be("user-2");
        entity.UpdatedAt.Should().Be(t1);
        entity.UpdatedBy.Should().Be("user-2");

        entity.TouchDeleted("user-3", t2);
        entity.DeletedAt.Should().Be(t2);
        entity.DeletedBy.Should().Be("user-3");
    }

    [Fact]
    public void MarkMethods_WithGuid_FormatsAsString()
    {
        var id = new OrderId(Guid.NewGuid());
        var entity = new TestAuditableEntity(id);
        var userGuid = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        entity.TouchCreatedGuid(userGuid, now);
        entity.CreatedBy.Should().Be(userGuid.ToString());
    }

    [Fact]
    public void EntitiesWithSameId_AreEqual_RegardlessOfAuditFields()
    {
        var id = new OrderId(Guid.NewGuid());
        var e1 = new TestAuditableEntity(id, DateTimeOffset.UtcNow, "user-a");
        var e2 = new TestAuditableEntity(id, DateTimeOffset.UtcNow.AddHours(1), "user-b");

        e1.Should().Be(e2);
        (e1 == e2).Should().BeTrue();
    }

    [Fact]
    public void Constructor_ParameterlessAndGuidCreator_InitializeExpectedAuditState()
    {
        var defaultEntity = new TestAuditableEntity();
        defaultEntity.Id.Should().Be(default(OrderId));
        defaultEntity.IsDeleted.Should().BeFalse();

        var id = new OrderId(Guid.NewGuid());
        var creatorGuid = Guid.NewGuid();
        var createdAt = new DateTimeOffset(2026, 10, 1, 10, 0, 0, TimeSpan.Zero);

        var guidEntity = new TestAuditableEntity(id, creatorGuid, createdAt);
        guidEntity.Id.Should().Be(id);
        guidEntity.CreatedAt.Should().Be(createdAt);
        guidEntity.CreatedBy.Should().Be(creatorGuid.ToString());
        guidEntity.IsDeleted.Should().BeFalse();

        var modifiedAt = createdAt.AddMinutes(30);
        var fullEntity = new TestAuditableEntity(id, createdAt, "creator", modifiedAt, "modifier");
        fullEntity.LastModifiedAt.Should().Be(modifiedAt);
        fullEntity.LastModifiedBy.Should().Be("modifier");
    }

    [Fact]
    public void MarkAsUpdatedAndDeleted_AllOverloads_UpdateFieldsAndIsDeleted()
    {
        var entity = new TestAuditableEntity(new OrderId(Guid.NewGuid()));
        var t0 = new DateTimeOffset(2026, 10, 1, 12, 0, 0, TimeSpan.Zero);
        var updaterGuid = Guid.NewGuid();
        var deleterGuid = Guid.NewGuid();

        entity.TouchUpdatedGuid(updaterGuid, t0);
        entity.LastModifiedAt.Should().Be(t0);
        entity.LastModifiedBy.Should().Be(updaterGuid.ToString());

        entity.MarkAsUpdated("pub-upd", t0.AddMinutes(1));
        entity.LastModifiedAt.Should().Be(t0.AddMinutes(1));
        entity.LastModifiedBy.Should().Be("pub-upd");

        entity.MarkAsUpdated(updaterGuid, t0.AddMinutes(2));
        entity.LastModifiedAt.Should().Be(t0.AddMinutes(2));
        entity.LastModifiedBy.Should().Be(updaterGuid.ToString());

        entity.IsDeleted.Should().BeFalse();

        entity.TouchDeletedGuid(deleterGuid, t0.AddMinutes(3));
        entity.DeletedAt.Should().Be(t0.AddMinutes(3));
        entity.DeletedBy.Should().Be(deleterGuid.ToString());
        entity.IsDeleted.Should().BeTrue();

        entity.MarkAsDeleted("pub-del", t0.AddMinutes(4));
        entity.DeletedAt.Should().Be(t0.AddMinutes(4));
        entity.DeletedBy.Should().Be("pub-del");

        entity.MarkAsDeleted(deleterGuid, t0.AddMinutes(5));
        entity.DeletedAt.Should().Be(t0.AddMinutes(5));
        entity.DeletedBy.Should().Be(deleterGuid.ToString());
    }
}
