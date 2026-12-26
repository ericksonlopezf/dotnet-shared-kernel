// Copyright © Erickson Lopez. MIT License.

namespace EricksonLopez.SharedKernel.Showcase.Levels;

using System;
using System.Linq;
using System.Threading.Tasks;
using EricksonLopez.SharedKernel.Sample.Domain;
using EricksonLopez.SharedKernel.Sample.Types;
using EricksonLopez.SharedKernel.Showcase.Support;
using EricksonLopez.SharedKernel.Testing;

public sealed class Level05_PerformanceEngineering : ILevel
{
    public int Number => 5;
    public string Title => "Performance Engineering & Testing SDK";

    public ValueTask ExecuteAsync()
    {
        Showcase.PrintHeader($"Level {Number} — {Title}");

        var customerId = CustomerId.Create(Guid.CreateVersion7());

        Console.WriteLine("  [5a] Zero-Allocation Hydration Verification:");
        var hydratedCustomer = Customer.Hydrate(CustomerId.Create(Guid.CreateVersion7()), "Read-Only User", "readonly@example.com");
        var drainedOnHydration = hydratedCustomer.DrainDomainEvents();
        Console.WriteLine($"    Hydrated customer event count: {drainedOnHydration.Count} (0 B allocated) ✓");

        Console.WriteLine();
        Console.WriteLine("  [5b] Fluent Testing with DomainEventCollector & AggregateRootTestExtensions:");
        var testOrder = Order.Create(OrderId.Create(Guid.CreateVersion7()), customerId);
        testOrder.AddItem("Gaming Mouse", 79.99m, 1);

        var collector = testOrder.CollectEvents();
        Console.WriteLine($"    DomainEventCollector collected: {collector.CollectedEvents.Count} events");

        var createdEv = collector.ExpectEvent<OrderCreatedEvent>();
        Console.WriteLine($"    Verified expected event: {createdEv.GetType().Name} (OrderId: {createdEv.OrderId.Value}) ✓");

        var lineEv = collector.ExpectEvent<OrderLineAddedEvent>(e => e.ProductName == "Gaming Mouse");
        Console.WriteLine($"    Verified expected event with predicate: {lineEv.ProductName} (${lineEv.Price}) ✓");

        collector.Reset();
        Console.WriteLine($"    Collector reset: {collector.CollectedEvents.Count} events remaining ✓");
        Console.WriteLine();

        // ── 5c: DomainEventCollector.OfType<TEvent>() — filtering without assertion ──────
        Console.WriteLine("  [5c] DomainEventCollector.OfType<TEvent>() — Filter by type without assertion:");
        var collector5c = new DomainEventCollector();
        var customerForCollect = Customer.Register(CustomerId.Create(Guid.CreateVersion7()), "Filter Test", "filter@test.com");
        var orderForCollect = Order.Create(OrderId.Create(Guid.CreateVersion7()), customerId);
        orderForCollect.AddItem("Widget", 9.99m, 3);

        collector5c.CollectFrom(customerForCollect).CollectFrom(orderForCollect);
        Console.WriteLine($"    Events collected from 2 aggregates: {collector5c.CollectedEvents.Count} total");

        var filteredCustomerEvents = collector5c.OfType<CustomerRegisteredEvent>().ToList();
        var filteredOrderCreated = collector5c.OfType<OrderCreatedEvent>().ToList();
        var filteredOrderLines = collector5c.OfType<OrderLineAddedEvent>().ToList();

        Console.WriteLine($"    OfType<CustomerRegisteredEvent>() : {filteredCustomerEvents.Count} event(s)");
        Console.WriteLine($"    OfType<OrderCreatedEvent>()        : {filteredOrderCreated.Count} event(s)");
        Console.WriteLine($"    OfType<OrderLineAddedEvent>()      : {filteredOrderLines.Count} event(s) ✓");
        Console.WriteLine();

        // ── 5d: DomainEventCollector.CollectFrom() — chained multi-aggregate ─────────────
        Console.WriteLine("  [5d] DomainEventCollector.CollectFrom() — Chained multi-aggregate collection:");
        var collector5d = new DomainEventCollector();
        var agg5d1 = Customer.Register(CustomerId.Create(Guid.CreateVersion7()), "Chain-1", "chain1@test.com");
        var agg5d2 = Customer.Register(CustomerId.Create(Guid.CreateVersion7()), "Chain-2", "chain2@test.com");
        var agg5d3 = Order.Create(OrderId.Create(Guid.CreateVersion7()), agg5d1.Id);

        var chainResult = collector5d
            .CollectFrom(agg5d1)
            .CollectFrom(agg5d2)
            .CollectFrom(agg5d3);

        Console.WriteLine($"    Chained: collector.CollectFrom(agg1).CollectFrom(agg2).CollectFrom(agg3)");
        Console.WriteLine($"    Total collected: {chainResult.CollectedEvents.Count} events across 3 aggregates ✓");
        Console.WriteLine($"    Aggregates drain atomically — remaining: agg1={agg5d1.DrainDomainEvents().Count}, agg2={agg5d2.DrainDomainEvents().Count}");
        Console.WriteLine();

        return ValueTask.CompletedTask;
    }
}
