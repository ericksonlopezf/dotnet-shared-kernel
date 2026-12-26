// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using AwesomeAssertions;
using EricksonLopez.Events.Contracts;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.ConsumerDomains.Sales;
using Xunit;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Tests.Tier2_BoundaryAndCornerCases;

public sealed class NullCollectionAndBoundaryTests
{
    private sealed class BoundaryAggregate(Guid id) : AggregateRoot<Guid>(id)
    {
        public void Emit(IDomainEvent evt) => RaiseDomainEvent(evt);
    }

    private sealed record NullBoundaryEvent(int Index) : DomainEvent;

    [Fact]
    public void RaiseDomainEvent_WithNull_ThrowsArgumentNullException()
    {
        var agg = new BoundaryAggregate(Guid.NewGuid());

        var act = () => agg.Emit(null!);
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void RequeueDomainEvents_WithNullCollection_ThrowsArgumentNullException()
    {
        var agg = new BoundaryAggregate(Guid.NewGuid());

        var act = () => agg.RequeueDomainEvents(null!);
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void RequeueDomainEvents_WithCollectionContainingNullElement_ThrowsArgumentException()
    {
        var agg = new BoundaryAggregate(Guid.NewGuid());
        var validEvt = new NullBoundaryEvent(1);
        var list = new List<IDomainEvent> { validEvt, null! };

        var act = () => agg.RequeueDomainEvents(list);
        act.Should().Throw<ArgumentException>()
            .WithMessage("*cannot contain null elements*");
    }

    [Fact]
    public void RequeueDomainEvents_WithDuplicateEventIdsInBatch_ThrowsArgumentException()
    {
        var agg = new BoundaryAggregate(Guid.NewGuid());
        var evt = new NullBoundaryEvent(42);
        var batchWithDuplicates = new List<IDomainEvent> { evt, evt };

        var act = () => agg.RequeueDomainEvents(batchWithDuplicates);
        act.Should().Throw<ArgumentException>()
            .WithMessage("*contains duplicate events*");
    }

    [Fact]
    public void RequeueDomainEvents_WhenEventAlreadyPendingInAggregate_ThrowsArgumentException()
    {
        var agg = new BoundaryAggregate(Guid.NewGuid());
        var existingEvt = new NullBoundaryEvent(100);
        agg.Emit(existingEvt);

        // Attempt to requeue the exact same event that is already pending
        var incoming = new List<IDomainEvent> { existingEvt };

        var act = () => agg.RequeueDomainEvents(incoming);
        act.Should().Throw<ArgumentException>()
            .WithMessage("*already exists in the aggregate*");
    }

    [Fact]
    public void ExtremeCollectionStress_DrainAndRequeueLargeEventBatches_OperatesReliably()
    {
        var agg = new BoundaryAggregate(Guid.NewGuid());
        const int count = 2500;

        for (var i = 0; i < count; i++)
        {
            agg.Emit(new NullBoundaryEvent(i));
        }

        agg.PendingDomainEventsCount.Should().Be(count);

        var drained = agg.DrainDomainEvents();
        drained.Count.Should().Be(count);
        agg.PendingDomainEventsCount.Should().Be(0);

        // Requeue the entire 2500 event collection
        agg.RequeueDomainEvents(drained);
        agg.PendingDomainEventsCount.Should().Be(count);

        var redrained = agg.DrainDomainEvents();
        redrained.Count.Should().Be(count);
    }
}
