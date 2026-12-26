// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AwesomeAssertions;
using EricksonLopez.Events.Contracts;
using EricksonLopez.Events.Identifiers;
using EricksonLopez.SharedKernel;
using Xunit;

namespace EricksonLopez.SharedKernel.UnitTests.Adversarial;

public class AuditableEntityEmpiricalChallengeTests
{
    private sealed record ChallengeSampleDomainEvent(string Description) : DomainEvent;

    [Fact]
    public void Constructor_WithDefaultStrongId_ThrowsArgumentException()
    {
        var defaultId = new EventId(Guid.Empty);
        Action act = () => { var _ = new ChallengeTestAuditableEntity(defaultId); };
        act.Should().Throw<ArgumentException>()
            .WithMessage("*Entity identity cannot be default.*");
    }

    [Fact]
    public void Entity_EqualityAndHashCode_StrictlyBasedOnIdentity()
    {
        var id = EventId.New();
        var e1 = new ChallengeTestAuditableEntity(id, DateTimeOffset.UtcNow, "UserA");
        var e2 = new ChallengeTestAuditableEntity(id, DateTimeOffset.UtcNow.AddDays(1), "UserB");

        e1.Should().Be(e2);
        (e1 == e2).Should().BeTrue();
        (e1 != e2).Should().BeFalse();
        e1.Equals((object)e2).Should().BeTrue();
        e1.GetHashCode().Should().Be(e2.GetHashCode());

        var differentId = EventId.New();
        var e3 = new ChallengeTestAuditableEntity(differentId, e1.CreatedAt, e1.CreatedBy);
        e1.Should().NotBe(e3);
        (e1 == e3).Should().BeFalse();
        (e1 != e3).Should().BeTrue();
    }

    [Fact]
    public void Entity_EqualityWithNull_ReturnsFalseWithoutThrowing()
    {
        var entity = new ChallengeTestAuditableEntity(EventId.New());
        ChallengeTestAuditableEntity? nullEntity = null;

        entity.Equals(nullEntity).Should().BeFalse();
        (entity == nullEntity).Should().BeFalse();
        (nullEntity == entity).Should().BeFalse();
        (entity != nullEntity).Should().BeTrue();
        (nullEntity != entity).Should().BeTrue();
    }

    [Fact]
    public void Entity_InHashSetAndDictionary_RemainsRetrievableAfterAuditMutations()
    {
        var id = EventId.New();
        var entity = new ChallengeTestAuditableEntity(id);
        var set = new HashSet<ChallengeTestAuditableEntity> { entity };
        var dict = new Dictionary<ChallengeTestAuditableEntity, string> { [entity] = "ActivePayload" };

        int initialHashCode = entity.GetHashCode();

        // Perform successive mutations
        var t0 = DateTimeOffset.UtcNow;
        entity.TriggerMarkCreated("user_creator", t0);
        entity.TriggerMarkUpdated("user_modifier_1", t0.AddMinutes(5));
        entity.TriggerMarkUpdated("user_modifier_2", t0.AddMinutes(10));
        entity.TriggerMarkDeleted("user_deleter", t0.AddMinutes(15));

        // Assert HashCode did not change
        entity.GetHashCode().Should().Be(initialHashCode);

        // Assert entity is still found in HashSet and Dictionary
        set.Contains(entity).Should().BeTrue();
        dict.ContainsKey(entity).Should().BeTrue();
        dict[entity].Should().Be("ActivePayload");
    }

    [Fact]
    public void AuditableEntity_AcrossFullLifecycle_MutatesAuditStateCorrectly()
    {
        var id = EventId.New();
        var entity = new ChallengeTestAuditableEntity(id);

        entity.Id.Should().Be(id);
        entity.CreatedAt.Should().Be(default);
        entity.CreatedBy.Should().BeNull();
        entity.LastModifiedAt.Should().BeNull();
        entity.LastModifiedBy.Should().BeNull();
        entity.UpdatedAt.Should().BeNull();
        entity.UpdatedBy.Should().BeNull();
        entity.DeletedAt.Should().BeNull();
        entity.DeletedBy.Should().BeNull();

        // Stage 1: Created
        var createTime = new DateTimeOffset(2026, 11, 6, 10, 0, 0, TimeSpan.FromHours(-4));
        entity.TriggerMarkCreated("system_bootstrap", createTime);
        entity.CreatedAt.Should().Be(createTime);
        entity.CreatedBy.Should().Be("system_bootstrap");

        // Stage 2: Updated with String
        var updateTime1 = createTime.AddHours(2);
        entity.TriggerMarkUpdated("admin_user", updateTime1);
        entity.LastModifiedAt.Should().Be(updateTime1);
        entity.LastModifiedBy.Should().Be("admin_user");
        entity.UpdatedAt.Should().Be(updateTime1);
        entity.UpdatedBy.Should().Be("admin_user");

        // Stage 3: Updated with Guid
        var userGuid = Guid.NewGuid();
        var updateTime2 = createTime.AddHours(5);
        entity.TriggerMarkUpdated(userGuid, updateTime2);
        entity.LastModifiedAt.Should().Be(updateTime2);
        entity.LastModifiedBy.Should().Be(userGuid.ToString());
        entity.UpdatedAt.Should().Be(updateTime2);
        entity.UpdatedBy.Should().Be(userGuid.ToString());

        // Stage 4: Soft-Deleted
        var deleteGuid = Guid.NewGuid();
        var deleteTime = createTime.AddDays(1);
        entity.TriggerMarkDeleted(deleteGuid, deleteTime);
        entity.DeletedAt.Should().Be(deleteTime);
        entity.DeletedBy.Should().Be(deleteGuid.ToString());
    }

    [Fact]
    public void DateTimeOffset_TimezonesAndOffsets_PreservedAccurately()
    {
        var drOffset = TimeSpan.FromHours(-4);
        var tokyoOffset = TimeSpan.FromHours(9);
        var utcOffset = TimeSpan.Zero;

        var drTime = new DateTimeOffset(2026, 11, 6, 14, 30, 0, drOffset);
        var tokyoTime = drTime.ToOffset(tokyoOffset);
        var utcTime = drTime.ToOffset(utcOffset);

        var id = EventId.New();
        var entity = new ChallengeTestAuditableEntity(id, drTime, "dr_user");

        // Temporal equality holds across representations
        entity.CreatedAt.Should().Be(drTime);
        entity.CreatedAt.Should().Be(tokyoTime);
        entity.CreatedAt.Should().Be(utcTime);

        // Exact offset preservation
        entity.CreatedAt.Offset.Should().Be(drOffset);

        // Modification in Tokyo offset
        entity.TriggerMarkUpdated("tokyo_user", tokyoTime);
        entity.LastModifiedAt!.Value.Offset.Should().Be(tokyoOffset);
    }

    [Fact]
    public void AuditableAggregateRoot_WhenEventsRaised_IntegratesAuditingWithDomainEvents()
    {
        var id = EventId.New();
        var agg = new ChallengeTestAuditableAggregateRoot(id);
        var now = DateTimeOffset.UtcNow;

        agg.TriggerMarkCreated("billing_agent", now);
        agg.CreatedAt.Should().Be(now);
        agg.CreatedBy.Should().Be("billing_agent");

        agg.PendingDomainEventsCount.Should().Be(0);
        agg.DomainEvents.Should().BeEmpty();

        var evt1 = new ChallengeSampleDomainEvent("Event 1");
        var evt2 = new ChallengeSampleDomainEvent("Event 2");

        agg.TriggerRaiseDomainEvent(evt1);
        agg.TriggerRaiseDomainEvent(evt2);

        agg.PendingDomainEventsCount.Should().Be(2);
        agg.DomainEvents.Should().HaveCount(2);

        var drained = agg.DrainDomainEvents();
        drained.Should().HaveCount(2);
        agg.PendingDomainEventsCount.Should().Be(0);

        // Mutate audit while requeueing
        agg.TriggerMarkUpdated("requeue_handler", DateTimeOffset.UtcNow);
        agg.LastModifiedBy.Should().Be("requeue_handler");

        agg.RequeueDomainEvents(drained);
        agg.PendingDomainEventsCount.Should().Be(2);
        agg.DomainEvents[0].Should().BeSameAs(evt1);
        agg.DomainEvents[1].Should().BeSameAs(evt2);
    }

    [Fact]
    public void SharedKernelAssembly_OnTypeScan_ContainsNoNonGenericEntityOrAggregateRoot()
    {
        var asm = typeof(AuditableEntity<>).Assembly;
        var exportedTypes = asm.GetExportedTypes();

        // Ensure there is NO non-generic Entity or AggregateRoot class
        var nonGenericEntity = exportedTypes.FirstOrDefault(t => t.Name == "Entity" && !t.IsGenericType);
        nonGenericEntity.Should().BeNull("Assembly must not contain a legacy non-generic Entity class");

        var nonGenericAggregate = exportedTypes.FirstOrDefault(t => t.Name == "AggregateRoot" && !t.IsGenericType);
        nonGenericAggregate.Should().BeNull("Assembly must not contain a legacy non-generic AggregateRoot class");

        var nonGenericAuditable = exportedTypes.FirstOrDefault(t => t.Name == "AuditableEntity" && !t.IsGenericType);
        nonGenericAuditable.Should().BeNull("Assembly must not contain a non-generic AuditableEntity class");

        // Verify generic constraints on AuditableEntity<TId>
        var auditableEntityType = typeof(AuditableEntity<>);
        var genericParam = auditableEntityType.GetGenericArguments()[0];
        genericParam.GetGenericParameterConstraints().Should().Contain(typeof(IEquatable<>).MakeGenericType(genericParam));
    }
}
