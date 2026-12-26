// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading.Tasks;
using AwesomeAssertions;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.ConsumerDomains.Identity;
using EricksonLopez.SharedKernel.ConsumerDomains.Sales;
using Xunit;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Tests.Tier3_CrossFeatureCombinations;

public sealed class EventRaisingWithTimeScopingTests
{
    [Fact]
    public void RaiseDomainEvent_WithinTimeScope_InheritsExactScopeTimestamp()
    {
        var fixedTime = new DateTimeOffset(2026, 7, 10, 9, 30, 0, TimeSpan.Zero);

        using (OperationTimeContext.BeginScope(fixedTime))
        {
            var order = Order.Create(OrderId.New(), Guid.NewGuid(), CustomerReference.New());
            var events = order.DrainDomainEvents();

            events.Count.Should().Be(1);
            events[0].OccurredAt.Should().Be(fixedTime);
        }
    }

    [Fact]
    public void RaiseDomainEvent_AcrossNestedTimeScopes_AssignsDepthTimestamps()
    {
        var outerTime = new DateTimeOffset(2026, 3, 1, 10, 0, 0, TimeSpan.Zero);
        var innerTime = new DateTimeOffset(2026, 3, 1, 11, 0, 0, TimeSpan.Zero);

        using (OperationTimeContext.BeginScope(outerTime))
        {
            var user = User.Register(UserId.New(), TenantId.New(), "admin@example.com", "admin");

            using (OperationTimeContext.BeginScope(innerTime))
            {
                user.AssignRole("SuperAdmin");
            }

            user.Deactivate("Audit Review");

            var events = user.DrainDomainEvents();
            events.Count.Should().Be(3);

            events[0].Should().BeOfType<UserRegisteredDomainEvent>();
            events[0].OccurredAt.Should().Be(outerTime);

            events[1].Should().BeOfType<RoleAssignedDomainEvent>();
            events[1].OccurredAt.Should().Be(innerTime);

            events[2].Should().BeOfType<UserDeactivatedDomainEvent>();
            events[2].OccurredAt.Should().Be(outerTime); // Restored outer time!
        }
    }

    [Fact]
    public void MultipleAggregates_EmittingEventsInSameScope_ShareIdenticalMillisecondTimestamp()
    {
        var fixedTime = new DateTimeOffset(2026, 11, 20, 18, 45, 30, 500, TimeSpan.Zero);

        using (OperationTimeContext.BeginScope(fixedTime))
        {
            var order = Order.Create(OrderId.New(), Guid.NewGuid(), CustomerReference.New());
            var user = User.Register(UserId.New(), TenantId.New(), "client@example.com", "client");

            var orderEvt = order.DrainDomainEvents()[0];
            var userEvt = user.DrainDomainEvents()[0];

            orderEvt.OccurredAt.Should().Be(fixedTime);
            userEvt.OccurredAt.Should().Be(fixedTime);
            orderEvt.OccurredAt.Should().Be(userEvt.OccurredAt);
        }
    }

    [Fact]
    public void RaiseDomainEvent_OutsideTimeScope_AssignsCurrentUtcTimestamp()
    {
        var before = DateTimeOffset.UtcNow;
        var order = Order.Create(OrderId.New(), Guid.NewGuid(), CustomerReference.New());
        var after = DateTimeOffset.UtcNow;

        var evt = order.DrainDomainEvents()[0];
        evt.OccurredAt.Should().BeOnOrAfter(before).And.BeOnOrBefore(after);
    }

    [Fact]
    public async Task ScopedEventRaising_AcrossAsyncYields_PreservesTimestampPrecision()
    {
        var fixedTime = new DateTimeOffset(2026, 8, 14, 12, 0, 0, TimeSpan.Zero);

        using (OperationTimeContext.BeginScope(fixedTime))
        {
            var order = Order.Create(OrderId.New(), Guid.NewGuid(), CustomerReference.New());
            order.AddLine("SKU-ASYNC", 99.99m, 1);

            await Task.Yield();
            await Task.Delay(10);

            order.Confirm();

            var events = order.DrainDomainEvents();
            events.Count.Should().Be(2);
            events[0].OccurredAt.Should().Be(fixedTime);
            events[1].OccurredAt.Should().Be(fixedTime);
        }
    }
}
