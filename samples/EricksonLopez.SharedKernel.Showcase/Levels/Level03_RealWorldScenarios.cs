// Copyright © Erickson Lopez. MIT License.

namespace EricksonLopez.SharedKernel.Showcase.Levels;

using System;
using System.Threading.Tasks;
using EricksonLopez.Events.Identifiers;
using EricksonLopez.SharedKernel.Sample.Domain;
using EricksonLopez.SharedKernel.Sample.Types;
using EricksonLopez.SharedKernel.Showcase.Support;

public sealed class Level03_RealWorldScenarios : ILevel
{
    public int Number => 3;
    public string Title => "Real-World Domain Modeling Scenarios";

    public ValueTask ExecuteAsync()
    {
        Showcase.PrintHeader($"Level {Number} — {Title}");

        var customerId = CustomerId.Create(Guid.CreateVersion7());

        // 3a: Aggregate Root state mutation and child entity lifecycle
        Console.WriteLine("  [3a] Aggregate Root State Lifecycle & Invariant Protection:");
        var orderId = OrderId.Create(Guid.CreateVersion7());
        var order = Order.Create(orderId, customerId);

        Console.WriteLine($"    Order created with ID: {order.Id.Value} via Order.Create factory");
        order.AddItem("Mechanical Keyboard", 149.99m, 1);
        order.AddItem("USB-C Cable", 19.99m, 2);

        Console.WriteLine($"    Total Order Amount (0-alloc indexed calculation): ${order.CalculateTotal():F2}");
        Console.WriteLine($"    Lines Collection (IReadOnlyList<OrderLine>): {order.Lines.Count} items (first: '{order.Lines[0].ProductName}')");

        var orderEvents = order.DrainDomainEvents();
        Console.WriteLine($"    Drained Domain Events count: {orderEvents.Count}");
        foreach (var ev in orderEvents)
        {
            Console.WriteLine($"      • Event: {ev.GetType().Name} | ID: {ev.Id} | Timestamp: {ev.OccurredAt:u}");
        }
        Console.WriteLine();

        // 3b: Semantic Entity Equality (Type + ID)
        Console.WriteLine("  [3b] Semantic Entity Equality (Type + ID):");
        var lineId = Guid.CreateVersion7();
        var line1 = new OrderLine(lineId, "Product A", 50m, 1);
        var line2 = new OrderLine(lineId, "Product A (Modified)", 50m, 1);
        var line3 = new OrderLine(Guid.CreateVersion7(), "Product A", 50m, 1);

        Console.WriteLine($"    line1.Id == line2.Id : {line1.Id == line2.Id}");
        Console.WriteLine($"    line1 == line2        : {line1 == line2} (same type and ID)");
        Console.WriteLine($"    line1.Equals(line2)   : {line1.Equals(line2)}");
        Console.WriteLine($"    line1 == line3        : {line1 == line3} (different ID)");
        Console.WriteLine($"    line1 != line3        : {line1 != line3}");
        Console.WriteLine();

        // 3c: Type isolation in entity equality
        Console.WriteLine("  [3c] Cross-Type Equality Isolation (Different entity types with same ID are unequal):");
        var sharedGuid = Guid.CreateVersion7();
        var productEntity = new SimpleProduct(sharedGuid, "Monitor 4K");
        var vendorEntity = new SimpleVendor(sharedGuid, "Tech Supplier Inc");

        Console.WriteLine($"    productEntity.Id == vendorEntity.Id : {productEntity.Id == vendorEntity.Id}");
        Console.WriteLine($"    productEntity.Equals(vendorEntity)  : {productEntity.Equals(vendorEntity)} (isolated by GetType())");
        Console.WriteLine();

        // ── 3d: DomainEvent(EventId, DateTimeOffset) — explicit constructor ─────────
        Console.WriteLine("  [3d] DomainEvent(EventId id, DateTimeOffset occurredAt) — Explicit constructor:");
        var explicitEventId = EventId.New();
        var explicitTimestamp = DateTimeOffset.UtcNow.AddHours(-1);
        var explicitEvent = new ExplicitIdTestEvent(explicitEventId, explicitTimestamp, "deterministic-payload");

        Console.WriteLine($"    ExplicitIdTestEvent.Id == supplied EventId : {explicitEvent.Id == explicitEventId}");
        Console.WriteLine($"    ExplicitIdTestEvent.OccurredAt == timestamp: {explicitEvent.OccurredAt == explicitTimestamp}");
        Console.WriteLine($"    .EventId alias (underlying Guid)           : {explicitEvent.EventId}");
        Console.WriteLine($"    .OccurredOn alias (same as OccurredAt)     : {explicitEvent.OccurredOn:O}");
        Console.WriteLine($"    Use case: deterministic event IDs in unit tests / idempotency guards ✓");
        Console.WriteLine();

        // ── 3e: DomainEvent(Guid, DateTimeOffset) — rehydration constructor ──────────
        Console.WriteLine("  [3e] DomainEvent(Guid eventId, DateTimeOffset occurredOn) — Rehydration constructor:");
        var historicalGuid = Guid.Parse("01960000-0000-7000-8000-000000000001");
        var historicalTimestamp = new DateTimeOffset(2026, 1, 15, 10, 30, 0, TimeSpan.Zero);
        var rehydrated = new RehydratedTestEvent(historicalGuid, historicalTimestamp, "event-store");

        Console.WriteLine($"    RehydratedTestEvent.Id.Value : {rehydrated.Id.Value}");
        Console.WriteLine($"    RehydratedTestEvent.OccurredAt: {rehydrated.OccurredAt:O}");
        Console.WriteLine($"    .EventId alias               : {rehydrated.EventId}");
        Console.WriteLine($"    .OccurredOn alias            : {rehydrated.OccurredOn:O}");
        Console.WriteLine($"    Use case: reconstruct historical events from an event store without altering original IDs ✓");
        Console.WriteLine();

        return ValueTask.CompletedTask;
    }
}
