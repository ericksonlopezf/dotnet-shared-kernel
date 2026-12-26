// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using AwesomeAssertions;
using EricksonLopez.SharedKernel.ConsumerDomains.Sales;
using Xunit;

namespace EricksonLopez.SharedKernel.ConsumerDomains.Tests.Tier3_CrossFeatureCombinations;

public sealed class EntityEqualityWithEventRaisingTests
{
    [Fact]
    public void Equals_BeforeAndAfterRaisingEvents_RemainsInvariant()
    {
        var orderId = OrderId.New();
        var tenantId = Guid.NewGuid();
        var customer = CustomerReference.New();

        var order1 = Order.Create(orderId, tenantId, customer);
        var order2 = Order.Create(orderId, tenantId, customer);

        order1.Equals(order2).Should().BeTrue();

        // Mutate order 1 by adding lines and confirming (raising new events)
        order1.AddLine("SKU-1", 100m, 1);
        order1.Confirm();

        // Even though order1 has 2 pending events and order2 has 1, identity equality MUST hold!
        order1.Equals(order2).Should().BeTrue();
        (order1 == order2).Should().BeTrue();
        order1.GetHashCode().Should().Be(order2.GetHashCode());
    }

    [Fact]
    public void Equals_AcrossEventDrainingLifecycle_RemainsConsistent()
    {
        var orderId = OrderId.New();
        var tenantId = Guid.NewGuid();
        var customer = CustomerReference.New();

        var order = Order.Create(orderId, tenantId, customer);
        order.AddLine("SKU-2", 50m, 2);

        // Snapshot in dictionary prior to drain
        var dict = new Dictionary<Order, string> { [order] = "Active" };

        // Drain events
        var drained = order.DrainDomainEvents();
        drained.Count.Should().Be(1);

        // HashCode and dictionary lookup must remain stable after drain
        dict.ContainsKey(order).Should().BeTrue();
        dict[order].Should().Be("Active");
    }

    [Fact]
    public void Entities_WithEqualIds_RemainEqualInSetsWhileRaisingEvents()
    {
        var orderId = OrderId.New();
        var tenantId = Guid.NewGuid();
        var customer = CustomerReference.New();

        var orderA = Order.Create(orderId, tenantId, customer);
        var orderB = Order.Create(orderId, tenantId, customer);

        var set = new HashSet<Order> { orderA };
        set.Contains(orderB).Should().BeTrue();

        orderA.Cancel("Testing Set Stability");
        set.Contains(orderB).Should().BeTrue();
    }

    [Fact]
    public void RequeueDomainEvents_AfterDraining_DoesNotAlterAggregateEquality()
    {
        var orderId = OrderId.New();
        var tenantId = Guid.NewGuid();
        var customer = CustomerReference.New();

        var order = Order.Create(orderId, tenantId, customer);
        var events = order.DrainDomainEvents();

        order.RequeueDomainEvents(events);

        var clone = Order.Create(orderId, tenantId, customer);
        order.Equals(clone).Should().BeTrue();
        (order == clone).Should().BeTrue();
    }

    [Fact]
    public void SiblingDerivedAggregates_WithSameId_AreNotEqualDespiteEventEmission()
    {
        var sharedId = OrderId.New();
        var tenantId = Guid.NewGuid();
        var customer = CustomerReference.New();

        var order = Order.Create(sharedId, tenantId, customer);
        order.ConfirmOrderLineDirectly(); // raise events

        // Sibling entity with same Id
        var line = new OrderLine(1, sharedId.Value, "SKU-A", 10m, 1);

        order.Equals(line).Should().BeFalse();
        (order == (object)line).Should().BeFalse();
    }
}

internal static class OrderTestExtensions
{
    public static void ConfirmOrderLineDirectly(this Order order)
    {
        order.AddLine("SKU-DIRECT", 25m, 1);
    }
}
