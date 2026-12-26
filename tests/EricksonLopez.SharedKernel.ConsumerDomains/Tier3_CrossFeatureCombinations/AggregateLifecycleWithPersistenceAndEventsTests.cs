// Copyright © Erickson Lopez. MIT License.
using System;
using System.Linq;
using System.Reflection;
using AwesomeAssertions;
using EricksonLopez.SharedKernel.ConsumerDomains.Accounting;
using EricksonLopez.SharedKernel.ConsumerDomains.Inventory;
using EricksonLopez.SharedKernel.ConsumerDomains.Sales;
using EricksonLopez.SharedKernel.Persistence;
using EricksonLopez.SharedKernel.Testing;
using Xunit;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Tests.Tier3_CrossFeatureCombinations;

public sealed class AggregateLifecycleWithPersistenceAndEventsTests
{
    [Fact]
    public void AggregateLifecycle_AcrossCreateDrainAndRollback_PreservesMetadataAndEvents()
    {
        // 1. Creation of aggregate
        var orderId = OrderId.New();
        var tenantId = Guid.NewGuid();
        var customer = CustomerReference.New();
        var order = Order.Create(orderId, tenantId, customer);

        // 2. Metadata verification
        var table = typeof(Order).GetCustomAttribute<TableAttribute>();
        table.Should().NotBeNull();
        table!.Name.Should().Be("orders");

        // 3. Domain event collection
        order.AddLine("SKU-OMEGA", 150m, 2);
        order.Confirm();
        order.PendingDomainEventsCount.Should().Be(2);

        // 4. Simulated SaveChanges: atomic drain
        var drained = order.DrainDomainEvents();
        drained.Count.Should().Be(2);
        order.PendingDomainEventsCount.Should().Be(0);

        // 5. Simulated Transaction Failure: requeue drained events
        order.RequeueDomainEvents(drained);
        order.PendingDomainEventsCount.Should().Be(2);

        // 6. Retry transaction: drain again successfully
        var retryDrained = order.DrainDomainEvents();
        retryDrained.Count.Should().Be(2);
        order.PendingDomainEventsCount.Should().Be(0);
    }

    [Fact]
    public void TransactionCoordinator_WhenSiblingAggregateFails_RollsBackDrainedEvents()
    {
        var tenantId = Guid.NewGuid();

        // Aggregate 1: Sales Order
        var order = Order.Create(OrderId.New(), tenantId, CustomerReference.New());
        order.AddLine("SKU-ITEM", 100m, 1);
        order.Confirm();

        // Aggregate 2: Inventory Item (insufficient stock)
        var item = InventoryItem.Create(InventoryItemId.New(), tenantId, "SKU-ITEM", WarehouseId.New(), 0);

        // SaveChanges step 1: drain events from all tracked aggregates
        var orderEvents = order.DrainDomainEvents();
        orderEvents.Count.Should().Be(2);

        // SaveChanges step 2: execute inventory operation, which fails due to domain rule!
        Action reserveAct = () => item.ReserveStock(5, Guid.NewGuid());
        reserveAct.Should().Throw<InvalidOperationException>();

        // SaveChanges step 3: transaction rolls back -> requeue drained order events
        order.RequeueDomainEvents(orderEvents);

        // Verify order events are fully preserved in aggregate for subsequent retry
        order.PendingDomainEventsCount.Should().Be(2);
        order.DomainEvents[0].Should().BeSameAs(orderEvents[0]);
        order.DomainEvents[1].Should().BeSameAs(orderEvents[1]);
    }

    [Fact]
    public void DomainEventCollector_WithPersistedAggregates_SpiesAndAssertsEvents()
    {
        var entry = JournalEntry.Create(JournalEntryId.New(), Guid.NewGuid(), "REF-SPY-01");
        entry.AddDebit(new AccountCode("1000-CASH"), 500m);
        entry.AddCredit(new AccountCode("4000-REV"), 500m);
        entry.Post();

        // Test utility helper drains events into collector
        var collector = entry.CollectEvents();

        collector.CollectedEvents.Count.Should().Be(2);
        collector.OfType<JournalEntryDraftedDomainEvent>().Any().Should().BeTrue();
        collector.OfType<JournalEntryPostedDomainEvent>().Any().Should().BeTrue();
        collector.ExpectEvent<JournalEntryPostedDomainEvent>(e => e.BalancedAmount == 500m);

        // Aggregate event list is drained
        entry.PendingDomainEventsCount.Should().Be(0);
    }

    [Fact]
    public void DrainDomainEvents_WhenCalledTwice_IsIdempotentAndSafe()
    {
        var order = Order.Create(OrderId.New(), Guid.NewGuid(), CustomerReference.New());
        var drain1 = order.DrainDomainEvents();
        var drain2 = order.DrainDomainEvents();

        drain1.Count.Should().Be(1);
        drain2.Should().BeEmpty();
    }

    [Fact]
    public void TenantScopedAttribute_OnParticipatingAggregates_IsPresentOnAll()
    {
        var salesTenantAttr = typeof(Order).GetCustomAttribute<TenantScopedAttribute>();
        var inventoryTenantAttr = typeof(InventoryItem).GetCustomAttribute<TenantScopedAttribute>();
        var accountingTenantAttr = typeof(JournalEntry).GetCustomAttribute<TenantScopedAttribute>();

        salesTenantAttr.Should().NotBeNull();
        inventoryTenantAttr.Should().NotBeNull();
        accountingTenantAttr.Should().NotBeNull();
    }
}
