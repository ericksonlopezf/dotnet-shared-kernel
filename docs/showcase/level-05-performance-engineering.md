# Level 05 — Performance Engineering & Testing SDK (`v5.0.0`)

> **Executable Source:** [`samples/EricksonLopez.SharedKernel.Showcase/Levels/Level05_PerformanceEngineering.cs`](../../samples/EricksonLopez.SharedKernel.Showcase/Levels/Level05_PerformanceEngineering.cs)

---

## Scenarios Demonstrated

1. **Zero-Allocation Read Hydration**:
   - `Customer.Hydrate(...)` constructs an `AggregateRoot<CustomerId>` with `_domainEvents == null`.
   - `hydratedCustomer.DrainDomainEvents()` returns an empty `IReadOnlyList<IDomainEvent>` with `0 B` heap allocation.
2. **Fluent Testing (`AggregateRootTestExtensions` & `DomainEventCollector`)**:
   - `var collector = testOrder.CollectEvents();` drains pending events into a test spy.
   - `collector.ExpectEvent<OrderCreatedEvent>()` and `collector.ExpectEvent<OrderLineAddedEvent>(predicate)` assert emission without mocking frameworks.
   - `collector.Reset()` clears collected events.
3. **Non-Throwing Filtering (`OfType<TEvent>`)**:
   - Filters `CollectedEvents` by concrete event type across multiple aggregates.
4. **Chained Multi-Aggregate Collection (`CollectFrom`)**:
   - `collector.CollectFrom(agg1).CollectFrom(agg2).CollectFrom(agg3)` drains multiple aggregates sequentially into one assertion scope.
