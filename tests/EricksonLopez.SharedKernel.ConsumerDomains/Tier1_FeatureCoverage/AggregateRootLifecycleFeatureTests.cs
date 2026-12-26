// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using AwesomeAssertions;
using EricksonLopez.Events.Contracts;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.ConsumerDomains.Sales;
using Xunit;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Tests.Tier1_FeatureCoverage;

public sealed class AggregateRootLifecycleFeatureTests
{
    private sealed class LifecycleAggregate(Guid id) : AggregateRoot<Guid>(id)
    {
        public void EmitEvent(IDomainEvent evt) => RaiseDomainEvent(evt);
    }

    private sealed record TestSampleEvent(string Message) : DomainEvent;

    [Fact]
    public void AggregateRoot_BeforeAnyEventRaised_HasZeroPendingEventsAndAllocatesEmptyList()
    {
        var agg = new LifecycleAggregate(Guid.NewGuid());

        agg.PendingDomainEventsCount.Should().Be(0);
        agg.DomainEvents.Should().BeEmpty();

        var drained = agg.DrainDomainEvents();
        drained.Should().BeEmpty();
    }

    [Fact]
    public void AggregateRoot_RaisingEvents_PreservesStrictFifoOrder()
    {
        var agg = new LifecycleAggregate(Guid.NewGuid());
        var evt1 = new TestSampleEvent("First");
        var evt2 = new TestSampleEvent("Second");
        var evt3 = new TestSampleEvent("Third");

        agg.EmitEvent(evt1);
        agg.EmitEvent(evt2);
        agg.EmitEvent(evt3);

        agg.PendingDomainEventsCount.Should().Be(3);
        agg.DomainEvents.Count.Should().Be(3);
        agg.DomainEvents[0].Should().BeSameAs(evt1);
        agg.DomainEvents[1].Should().BeSameAs(evt2);
        agg.DomainEvents[2].Should().BeSameAs(evt3);
    }

    [Fact]
    public void DrainDomainEvents_WhenEventsRaised_DetachesEventsAndLeavesAggregateEmpty()
    {
        var agg = new LifecycleAggregate(Guid.NewGuid());
        agg.EmitEvent(new TestSampleEvent("Pending-1"));
        agg.EmitEvent(new TestSampleEvent("Pending-2"));

        var drained = agg.DrainDomainEvents();
        drained.Count.Should().Be(2);

        agg.PendingDomainEventsCount.Should().Be(0);
        agg.DomainEvents.Should().BeEmpty();

        var secondDrain = agg.DrainDomainEvents();
        secondDrain.Should().BeEmpty();
    }

    [Fact]
    public void ClearDomainEvents_WhenEventsRaised_EmptiesEventBufferWithoutReturningElements()
    {
        var agg = new LifecycleAggregate(Guid.NewGuid());
        agg.EmitEvent(new TestSampleEvent("ToClear"));

        agg.PendingDomainEventsCount.Should().Be(1);
        agg.ClearDomainEvents();

        agg.PendingDomainEventsCount.Should().Be(0);
        agg.DomainEvents.Should().BeEmpty();
        agg.DrainDomainEvents().Should().BeEmpty();
    }

    [Fact]
    public void RequeueDomainEvents_WhenDrainedEarlier_RestoresEventsInChronologicalOrderBeforePendingEvents()
    {
        var agg = new LifecycleAggregate(Guid.NewGuid());
        var originalEvt = new TestSampleEvent("Original-1");
        agg.EmitEvent(originalEvt);

        var drained = agg.DrainDomainEvents();
        drained.Count.Should().Be(1);

        // Aggregate records a subsequent event after drainage
        var newEvt = new TestSampleEvent("New-2");
        agg.EmitEvent(newEvt);

        // Transaction rollback requeues the previously drained original event
        agg.RequeueDomainEvents(drained);

        agg.PendingDomainEventsCount.Should().Be(2);
        // Original event must be restored at the front (index 0), preserving causality
        agg.DomainEvents[0].Should().BeSameAs(originalEvt);
        agg.DomainEvents[1].Should().BeSameAs(newEvt);
    }

    [Fact]
    public void ConsumerAggregate_SalesOrder_FollowsFullLifecycleContract()
    {
        var order = Order.Create(OrderId.New(), Guid.NewGuid(), CustomerReference.New());
        order.PendingDomainEventsCount.Should().Be(1);
        order.DomainEvents[0].Should().BeOfType<OrderDraftCreatedDomainEvent>();

        order.AddLine("SKU-PRO-100", 49.99m, 2);
        order.Confirm();

        order.PendingDomainEventsCount.Should().Be(2);
        order.DomainEvents[1].Should().BeOfType<OrderPlacedDomainEvent>();

        var drained = order.DrainDomainEvents();
        drained.Count.Should().Be(2);
        order.PendingDomainEventsCount.Should().Be(0);
    }
}
