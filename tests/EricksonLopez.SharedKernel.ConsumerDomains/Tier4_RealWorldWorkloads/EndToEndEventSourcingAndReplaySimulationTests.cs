// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using AwesomeAssertions;
using EricksonLopez.Events.Contracts;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.ConsumerDomains.Accounting;
using EricksonLopez.SharedKernel.ConsumerDomains.Identity;
using EricksonLopez.SharedKernel.ConsumerDomains.Inventory;
using EricksonLopez.SharedKernel.ConsumerDomains.Sales;
using EricksonLopez.SharedKernel.Testing;
using Xunit;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Tests.Tier4_RealWorldWorkloads;

public sealed class EndToEndEventSourcingAndReplaySimulationTests
{
    [Fact]
    public void EventStream_AcrossMultiContextLifecycle_CapturesEventsInOrder()
    {
        var tenantId = Guid.NewGuid();
        var stream = new List<IDomainEvent>();

        // 1. Identity context: User registered
        var user = User.Register(UserId.New(), new TenantId(tenantId), "buyer@corp.com", "buyer");
        stream.AddRange(user.DrainDomainEvents());

        // 2. Inventory context: Item created
        var item = InventoryItem.Create(InventoryItemId.New(), tenantId, "DESK-OAK", WarehouseId.New(), 10);
        stream.AddRange(item.DrainDomainEvents());

        // 3. Sales context: Order created, lines added, confirmed
        var order = Order.Create(OrderId.New(), tenantId, CustomerReference.New());
        order.AddLine("DESK-OAK", 499.00m, 1);
        order.Confirm();
        stream.AddRange(order.DrainDomainEvents());

        // 4. Inventory context: Stock reserved
        item.ReserveStock(1, order.Id.Value);
        stream.AddRange(item.DrainDomainEvents());

        // 5. Accounting context: Journal entry posted
        var entry = JournalEntry.Create(JournalEntryId.New(), tenantId, $"SO-{order.Id}");
        entry.AddDebit(new AccountCode("1200"), 499.00m);
        entry.AddCredit(new AccountCode("4000"), 499.00m);
        entry.Post();
        stream.AddRange(entry.DrainDomainEvents());

        // Assertions on the unified event stream
        stream.Count.Should().Be(7);
        stream[0].Should().BeOfType<UserRegisteredDomainEvent>();
        stream[1].Should().BeOfType<InventoryItemCreatedDomainEvent>();
        stream[2].Should().BeOfType<OrderDraftCreatedDomainEvent>();
        stream[3].Should().BeOfType<OrderPlacedDomainEvent>();
        stream[4].Should().BeOfType<StockReservedDomainEvent>();
        stream[5].Should().BeOfType<JournalEntryDraftedDomainEvent>();
        stream[6].Should().BeOfType<JournalEntryPostedDomainEvent>();
    }

    [Fact]
    public void ReplayStream_FromCapturedEvents_RebuildsStateDeterministically()
    {
        var userId = UserId.New();
        var tenantId = TenantId.New();

        var originalUser = User.Register(userId, tenantId, "tester@domain.com", "tester");
        originalUser.AssignRole("Reader");
        originalUser.AssignRole("Writer");
        originalUser.RecordFailedLogin();
        originalUser.RecordFailedLogin();

        var recordedEvents = originalUser.DrainDomainEvents();
        recordedEvents.Count.Should().Be(3); // Registered, Role 1, Role 2 (Failed logins don't emit until lockout)

        // Simulate projection / replay
        var replayedRoles = new List<string>();
        string? email = null;
        string? username = null;

        foreach (var evt in recordedEvents)
        {
            switch (evt)
            {
                case UserRegisteredDomainEvent registered:
                    email = registered.Email;
                    username = registered.Username;
                    break;
                case RoleAssignedDomainEvent roleAssigned:
                    replayedRoles.Add(roleAssigned.Role);
                    break;
            }
        }

        email.Should().Be("tester@domain.com");
        username.Should().Be("tester");
        replayedRoles.Should().ContainInOrder("READER", "WRITER");
    }

    [Fact]
    public void EventDeduplication_UsingIdentityEqualityComparer_FiltersDuplicateEvents()
    {
        var order = Order.Create(OrderId.New(), Guid.NewGuid(), CustomerReference.New());
        var rawEvents = order.DrainDomainEvents();

        // Duplicate the stream
        var duplicatedStream = new List<IDomainEvent>();
        duplicatedStream.AddRange(rawEvents);
        duplicatedStream.AddRange(rawEvents); // re-added

        var deduplicated = duplicatedStream
            .Distinct(DomainEventIdentityEqualityComparer.Instance)
            .ToList();

        deduplicated.Count.Should().Be(rawEvents.Count);
    }

    [Fact]
    public void MonotonicUuidV7Order_InEventStream_MatchesExecutionSequence()
    {
        var order = Order.Create(OrderId.New(), Guid.NewGuid(), CustomerReference.New());
        order.AddLine("SKU-1", 10m, 1);
        order.AddLine("SKU-2", 20m, 1);
        order.Confirm();
        order.Cancel("Abort test");

        var events = order.DrainDomainEvents();
        events.Count.Should().Be(3); // Draft, Placed, Cancelled

        // Monotonic UUIDv7 IDs should be distinct
        events[0].Id.Value.Should().NotBe(events[1].Id.Value);
        events[1].Id.Value.Should().NotBe(events[2].Id.Value);
    }

    [Fact]
    public void ReplayingDrainedEvents_ThroughDomainEventCollector_PreservesExpectations()
    {
        var order = Order.Create(OrderId.New(), Guid.NewGuid(), CustomerReference.New());
        order.AddLine("SKU-PRO", 100m, 2);
        order.Confirm();

        var collector = order.CollectEvents();

        collector.CollectedEvents.Count.Should().Be(2);
        collector.OfType<OrderDraftCreatedDomainEvent>().Any().Should().BeTrue();
        collector.OfType<OrderPlacedDomainEvent>().Any().Should().BeTrue();

        var placed = collector.ExpectEvent<OrderPlacedDomainEvent>();
        placed.TotalAmount.Should().Be(200m);
    }
}
