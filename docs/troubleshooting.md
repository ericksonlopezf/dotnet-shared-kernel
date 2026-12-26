# Troubleshooting — EricksonLopez.SharedKernel (`v5.0.0`)

Common issues, diagnostic guidance, and resolutions when working with `EricksonLopez.SharedKernel`.

---

## 1. Error: `Entity identity cannot be default.`

**Symptom:**
```
System.ArgumentException: Entity identity cannot be default. (Parameter 'id')
```

**Cause:**  
`Entity<TId>(TId id)` enforces non-default identities upon instantiation (and for `Entity<string>`, rejects whitespace-only or `'\0'` strings per `BC-019`).

**Resolution:**  
Provide a valid, non-default identifier before instantiating the entity or aggregate:

```csharp
// ❌ Throws ArgumentException
var order = new Order(OrderId.Empty);

// ✅ Correct
var order = new Order(OrderId.Create());
```

---

## 2. Error: `CS0200` / `CS8852` when assigning `Entity<TId>.Id`

**Cause:**  
`Entity<TId>.Id` is `public TId Id { get; protected init; }`, preventing external mutation after object initialization.

**Resolution:**  
Pass the identifier to `base(id)` in your constructor:

```csharp
public sealed class Order : AggregateRoot<OrderId>
{
    public Order(OrderId id) : base(id) { }
}
```

---

## 3. Error: `NotSupportedException` from `DbContext.SaveChanges()`

**Cause:**  
Under `ADR-031` (`BC-017`), synchronous `DomainEventsInterceptor.SavingChanges` and `SavedChanges` invoke `IDomainEventDispatcher.Dispatch(...)`. Its default interface implementation throws `NotSupportedException` to prevent sync-over-async deadlocks.

**Resolution:**  
Use `await dbContext.SaveChangesAsync(ct)` in async pipelines, or implement `void Dispatch(IReadOnlyList<IDomainEvent>)` explicitly on synchronous dispatchers.

---

## 4. Error: `DomainEvent timestamp must be UTC` (`BC-018`)

**Cause:**  
Passing a local `DateTimeOffset` (e.g., `DateTimeOffset.Now`) to `DomainEvent(EventId, DateTimeOffset)` or `DomainEvent(Guid, DateTimeOffset)` triggers `ArgumentException`.

**Resolution:**  
Convert timestamps to UTC (`.ToUniversalTime()` or `DateTimeOffset.UtcNow`) before constructing the event.

---

## 5. Error: `RaiseDomainEvent(null)` throws `ArgumentNullException`

**Cause:**  
`AggregateRoot<TId>.RaiseDomainEvent` guards against `null` domain events.

**Resolution:**  
Always construct a concrete `IDomainEvent` / `DomainEvent` instance before calling `RaiseDomainEvent`.

---

## 6. Issue: Two entities with identical IDs evaluate as unequal

**Cause:**  
`Entity<TId>.Equals` requires exact runtime type equality (`GetType() == other.GetType()`) and rejects `default(TId)`, empty `IEntityId`, and whitespace `string` IDs. When comparing EF Core dynamic proxies, use `EntityEqualityComparer<TId>` from `EricksonLopez.SharedKernel.EntityFrameworkCore`.
