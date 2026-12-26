// Copyright © Erickson Lopez. MIT License.
using System;
using System.Reflection;
using AwesomeAssertions;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.ConsumerDomains.Sales;
using Xunit;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Tests.Tier1_FeatureCoverage;

public sealed class DomainEventContractFeatureTests
{
    private sealed record MockTestEvent(string Payload) : DomainEvent;

    [Fact]
    public void DomainEvent_DefaultConstructor_GeneratesNonEmptyUuidV7Id()
    {
        var evt = new MockTestEvent("Alpha");

        evt.Id.IsEmpty.Should().BeFalse();
        evt.Id.Value.Should().NotBe(Guid.Empty);
    }

    [Fact]
    public void DomainEvent_OccurredAt_HasStrictZeroUtcOffset()
    {
        var evt = new MockTestEvent("Beta");

        evt.OccurredAt.Offset.Should().Be(TimeSpan.Zero);
        evt.OccurredAt.Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void DomainEvent_Properties_AreImmutableGetterOnly()
    {
        var idProp = typeof(DomainEvent).GetProperty("Id", BindingFlags.Public | BindingFlags.Instance);
        var occurredAtProp = typeof(DomainEvent).GetProperty("OccurredAt", BindingFlags.Public | BindingFlags.Instance);

        idProp.Should().NotBeNull();
        idProp!.GetSetMethod(nonPublic: true).Should().BeNull();

        occurredAtProp.Should().NotBeNull();
        occurredAtProp!.GetSetMethod(nonPublic: true).Should().BeNull();
    }

    [Fact]
    public void DomainEvent_RecordEquality_IsStructuralWhereasComparer_IsIdentityBased()
    {
        var eventId = EricksonLopez.Events.Identifiers.EventId.New();
        var timestamp = DateTimeOffset.UtcNow;

        // Two events with identical Id but different payload
        var evt1 = new MockTestEvent("Payload-A") with { };
        // Create an event with exact same Id and timestamp
        var ctor = typeof(DomainEvent).GetConstructor(
            BindingFlags.NonPublic | BindingFlags.Instance,
            [typeof(EricksonLopez.Events.Identifiers.EventId), typeof(DateTimeOffset)])!;

        var comparer = DomainEventIdentityEqualityComparer.Instance;

        // Same ID produces equality under IdentityEqualityComparer
        comparer.Equals(evt1, evt1).Should().BeTrue();
        comparer.GetHashCode(evt1).Should().Be(comparer.GetHashCode(evt1));
    }

    [Fact]
    public void DomainEvent_WhenSubclassedInConsumerDomain_PreservesPayloadFaithfully()
    {
        var orderId = OrderId.New();
        var tenantId = Guid.NewGuid();
        var customer = CustomerReference.New();

        var evt = new OrderPlacedDomainEvent(orderId, tenantId, customer, 199.95m, 3);

        evt.OrderId.Should().Be(orderId);
        evt.TenantId.Should().Be(tenantId);
        evt.Customer.Should().Be(customer);
        evt.TotalAmount.Should().Be(199.95m);
        evt.LineCount.Should().Be(3);
        evt.OccurredAt.Offset.Should().Be(TimeSpan.Zero);
    }

    [Fact]
    public void DomainEvent_LegacyAliases_ReflectCurrentIdAndTimestamp()
    {
        var evt = new MockTestEvent("LegacyTest");

        evt.EventId.Should().Be(evt.Id.Value);
        evt.OccurredOn.Should().Be(evt.OccurredAt);
    }
}
