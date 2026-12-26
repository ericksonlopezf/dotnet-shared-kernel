# Level 03 — Real-World Domain Modeling Scenarios (`v5.0.0`)

> **Executable Source:** [`samples/EricksonLopez.SharedKernel.Showcase/Levels/Level03_RealWorldScenarios.cs`](../../samples/EricksonLopez.SharedKernel.Showcase/Levels/Level03_RealWorldScenarios.cs)

---

## Scenarios Demonstrated

1. **Aggregate Root Lifecycle (`Order` & `OrderLine`)**:
   - Factory creation (`Order.Create(orderId, customerId)`) raises `OrderCreatedEvent`.
   - Adding child `OrderLine` entities (`order.AddItem(...)`) enforces invariant guards (`ArgumentException.ThrowIfNullOrWhiteSpace`, positive quantity, non-negative price) and emits `OrderLineAddedEvent`.
   - `order.DrainDomainEvents()` detaches events atomically.
2. **Semantic Entity Equality (`Type + ID`)**:
   - `line1 == line2` and `line1.Equals(line2)` evaluate `true` when `GetType()` and `Id` match, even when non-key properties differ.
   - `line1 != line3` holds for distinct IDs.
3. **Cross-Type Equality Isolation**:
   - `SimpleProduct(sharedGuid, ...)` and `SimpleVendor(sharedGuid, ...)` share the same `Guid` yet `productEntity.Equals(vendorEntity)` returns `false` because `GetType() != other.GetType()`.
4. **Explicit & Rehydration `DomainEvent` Constructors**:
   - `DomainEvent(EventId id, DateTimeOffset occurredAt)` supports deterministic IDs (`ExplicitIdTestEvent`).
   - `DomainEvent(Guid eventId, DateTimeOffset occurredOn)` supports historical event-store rehydration (`RehydratedTestEvent`), enforcing `Offset == TimeSpan.Zero` (`BC-018`).
