// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using AwesomeAssertions;
using EricksonLopez.Events.Contracts;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.ConsumerDomains.Accounting;
using EricksonLopez.SharedKernel.ConsumerDomains.Sales;
using EricksonLopez.SharedKernel.Persistence;
using Xunit;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Tests.Tier3_CrossFeatureCombinations;

public sealed class PairwiseFeatureInteractionTests
{
    [Fact]
    public void Interaction_IdentityEquality_And_TimeScope()
    {
        var id = OrderId.New();
        var tenant = Guid.NewGuid();
        var customer = CustomerReference.New();

        Order order1;
        Order order2;

        using (OperationTimeContext.BeginScope(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)))
        {
            order1 = Order.Create(id, tenant, customer);
        }

        using (OperationTimeContext.BeginScope(new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero)))
        {
            order2 = Order.Create(id, tenant, customer);
        }

        // Even though created at completely different scoped times, identity equality holds!
        order1.Equals(order2).Should().BeTrue();
        (order1 == order2).Should().BeTrue();
        order1.OrderDate.Should().NotBe(order2.OrderDate);
    }

    [Fact]
    public void Interaction_EventRaising_And_ColumnMetadata()
    {
        var order = Order.Create(OrderId.New(), Guid.NewGuid(), CustomerReference.New());
        order.AddLine("SKU-INTERACT", 250m, 2);
        order.Confirm();

        var placedEvent = (OrderPlacedDomainEvent)order.DrainDomainEvents()[1];

        // Ensure event values match the aggregate's column properties
        placedEvent.OrderId.Should().Be(order.Id);
        placedEvent.TenantId.Should().Be(order.TenantId);
        placedEvent.TotalAmount.Should().Be(order.TotalAmount);
        placedEvent.LineCount.Should().Be(order.Lines.Count);
    }

    [Fact]
    public void Interaction_EventRequeue_And_IdentityEqualityComparer()
    {
        var entry = JournalEntry.Create(JournalEntryId.New(), Guid.NewGuid(), "REF-PAIR");
        entry.AddDebit(new AccountCode("1000"), 100m);
        entry.AddCredit(new AccountCode("2000"), 100m);
        entry.Post();

        var events = entry.DrainDomainEvents();
        var comparer = DomainEventIdentityEqualityComparer.Instance;

        var set = new HashSet<IDomainEvent>(comparer);
        foreach (var evt in events)
        {
            set.Add(evt).Should().BeTrue();
        }

        // Attempting to add an event with same Id should be detected as duplicate by identity comparer
        set.Add(events[0]).Should().BeFalse();
    }

    [Fact]
    public void Interaction_DifferentBoundedContextAggregates_WithIdenticalGuid_AreNotEqual()
    {
        var sharedGuid = Guid.NewGuid();
        var tenant = Guid.NewGuid();

        var order = Order.Create(new OrderId(sharedGuid), tenant, CustomerReference.New());
        var journal = JournalEntry.Create(new JournalEntryId(sharedGuid), tenant, "REF-CROSS");

        // Different aggregates in different bounded contexts cannot be equal even if underlying Guid matches
        order.Equals(journal).Should().BeFalse();
        (order == (object)journal).Should().BeFalse();
    }

    [Fact]
    public void Interaction_TimeScoping_And_DeterministicEventUuidV7Ordering()
    {
        var fixedTime = new DateTimeOffset(2026, 10, 31, 15, 0, 0, TimeSpan.Zero);

        using (OperationTimeContext.BeginScope(fixedTime))
        {
            var order = Order.Create(OrderId.New(), Guid.NewGuid(), CustomerReference.New());
            order.AddLine("SKU-1", 10m, 1);
            order.AddLine("SKU-2", 20m, 1);
            order.Confirm();

            var events = order.DrainDomainEvents();
            events.Count.Should().Be(2);

            // All events share the identical OccurredAt timestamp from scope
            events[0].OccurredAt.Should().Be(fixedTime);
            events[1].OccurredAt.Should().Be(fixedTime);

            // But each event has a unique monotonic UUIDv7 Id
            events[0].Id.Value.Should().NotBe(events[1].Id.Value);
        }
    }
}
