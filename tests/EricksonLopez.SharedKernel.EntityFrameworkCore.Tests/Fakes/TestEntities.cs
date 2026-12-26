// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.SharedKernel.EntityFrameworkCore.Tests.Fakes;

using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.TestingUtilities.Fakes;

public sealed record CustomerRegisteredEvent(CustomerId CustomerId, string Name) : DomainEvent;

public sealed record CustomerNameUpdatedEvent(CustomerId CustomerId, string NewName) : DomainEvent;

public sealed class CustomerAggregate : AggregateRoot<CustomerId>
{
    public string Name { get; private set; }

    // Parameterless constructor for EF Core materialization
    private CustomerAggregate() : base(CustomerId.Create(Guid.NewGuid()))
    {
        Name = string.Empty;
    }

    public CustomerAggregate(CustomerId id, string name) : base(id)
    {
        Name = name;
        RaiseDomainEvent(new CustomerRegisteredEvent(id, name));
    }

    public void UpdateName(string newName)
    {
        Name = newName;
        RaiseDomainEvent(new CustomerNameUpdatedEvent(Id, newName));
    }
}

public sealed class PlainEntity
{
    public int Id { get; set; }
    public string Description { get; set; } = string.Empty;
}

public sealed class ThrowingRequeueEntity : IHasDomainEvents
{
    private readonly System.Collections.Generic.List<EricksonLopez.Events.Contracts.IDomainEvent> _events = [];

    public int Id { get; set; }

    public System.Collections.Generic.IReadOnlyList<EricksonLopez.Events.Contracts.IDomainEvent> DomainEvents => _events;

    public void AddEvent(EricksonLopez.Events.Contracts.IDomainEvent domainEvent) => _events.Add(domainEvent);

    public System.Collections.Generic.IReadOnlyList<EricksonLopez.Events.Contracts.IDomainEvent> DrainDomainEvents()
    {
        var copy = _events.ToArray();
        _events.Clear();
        return copy;
    }

    public void ClearDomainEvents() => _events.Clear();

    public void RequeueDomainEvents(System.Collections.Generic.IEnumerable<EricksonLopez.Events.Contracts.IDomainEvent> events)
        => throw new InvalidOperationException("Simulated RequeueDomainEvents failure.");
}


