# Level 01 — Quick Start & First Functional Usage (`v5.0.0`)

> **Executable Source:** [`samples/EricksonLopez.SharedKernel.Showcase/Levels/Level01_QuickStart.cs`](../../samples/EricksonLopez.SharedKernel.Showcase/Levels/Level01_QuickStart.cs)

---

## Step 1: Install Core Package

```bash
dotnet add package EricksonLopez.SharedKernel
```

---

## Step 2: Define a Strongly-Typed ID, Aggregate Root, and Drain Events

```csharp
using System;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;
using EricksonLopez.SharedKernel;

public readonly record struct CustomerId(Guid Value) : IStrongId<CustomerId, Guid>
{
    public static string PrimitiveName => nameof(CustomerId);
    public bool IsDefault => Value == Guid.Empty;
    public static CustomerId Empty => new(Guid.Empty);
    public static CustomerId Create() => new(Guid.CreateVersion7());
    public static CustomerId Create(Guid value) => new(value);

    public static bool TryCreate(Guid value, out CustomerId result, out PrimitiveError validationError)
    {
        result = new(value);
        validationError = default;
        return true;
    }
}

public sealed record CustomerRegisteredEvent(CustomerId CustomerId, string Name, string Email) : DomainEvent;

public sealed class Customer : AggregateRoot<CustomerId>
{
    public string Name { get; private set; }
    public string Email { get; private set; }

    private Customer(CustomerId id, string name, string email) : base(id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        Name = name;
        Email = email;
    }

    public static Customer Register(CustomerId id, string name, string email)
    {
        var customer = new Customer(id, name, email);
        customer.RaiseDomainEvent(new CustomerRegisteredEvent(id, name, email));
        return customer;
    }
}
```

Execute in application flow:

```csharp
var customerId = CustomerId.Create(Guid.CreateVersion7());
var customer = Customer.Register(customerId, "Alice Smith", "alice@example.com");

var initialEvents = customer.DrainDomainEvents();
// initialEvents.Count == 1; subsequent DrainDomainEvents().Count == 0 (0 B)
```
