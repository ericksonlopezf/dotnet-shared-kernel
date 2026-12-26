// Copyright © Erickson Lopez. MIT License.
using System;
using BenchmarkDotNet.Attributes;
using EricksonLopez.SharedKernel;

namespace EricksonLopez.SharedKernel.Benchmarks;

/// <summary>
/// Benchmarks entity equality, hash code generation, and domain event lifecycle throughput on aggregate roots.
/// </summary>
[MemoryDiagnoser]
public class SharedKernelBenchmarks
{
    private readonly Guid _guid1 = Guid.NewGuid();
    private readonly Guid _guid2 = Guid.NewGuid();
    private readonly BenchmarkEntity _entity1;
    private readonly BenchmarkEntity _entitySameId;
    private readonly BenchmarkEntity _entityDifferentId;
    private readonly BenchmarkAggregate _aggregateNoEvents;
    private readonly BenchmarkAggregate _aggregateWithEvents;
    private readonly BenchmarkDomainEvent _sampleEvent = new();

    /// <summary>
    /// Initializes benchmark entities, aggregate roots, and sample domain events.
    /// </summary>
    public SharedKernelBenchmarks()
    {
        _entity1 = new BenchmarkEntity(_guid1);
        _entitySameId = new BenchmarkEntity(_guid1);
        _entityDifferentId = new BenchmarkEntity(_guid2);
        _aggregateNoEvents = new BenchmarkAggregate(_guid1);
        _aggregateWithEvents = new BenchmarkAggregate(_guid1);
        _aggregateWithEvents.RecordEvent(_sampleEvent);
    }

    /// <summary>
    /// Evaluates entity equality comparison with identical identifiers.
    /// </summary>
    /// <returns><see langword="true"/> if both entities are equal; otherwise, <see langword="false"/>.</returns>
    [Benchmark]
    public bool EntityEquality_SameId()
    {
        return _entity1.Equals(_entitySameId);
    }

    /// <summary>
    /// Evaluates entity equality comparison with distinct identifiers.
    /// </summary>
    /// <returns><see langword="true"/> if both entities are equal; otherwise, <see langword="false"/>.</returns>
    [Benchmark]
    public bool EntityEquality_DifferentId()
    {
        return _entity1.Equals(_entityDifferentId);
    }

    /// <summary>
    /// Computes hash code for an entity instance.
    /// </summary>
    /// <returns>The computed integer hash code.</returns>
    [Benchmark]
    public int EntityGetHashCode()
    {
        return _entity1.GetHashCode();
    }

    /// <summary>
    /// Drains domain events from an aggregate root with no recorded events.
    /// </summary>
    /// <returns>The count of drained events.</returns>
    [Benchmark]
    public int AggregateDrainDomainEvents_NoEvents()
    {
        return _aggregateNoEvents.DrainDomainEvents().Count;
    }

    /// <summary>
    /// Records and drains domain events from an aggregate root.
    /// </summary>
    /// <returns>The count of drained events.</returns>
    [Benchmark]
    public int AggregateDrainDomainEvents_WithEvents()
    {
        var aggregate = new BenchmarkAggregate(_guid1);
        aggregate.RecordEvent(_sampleEvent);
        return aggregate.DrainDomainEvents().Count;
    }

    /// <summary>
    /// Records a domain event initializing the internal event buffer.
    /// </summary>
    /// <returns>The updated aggregate root instance.</returns>
    [Benchmark]
    public BenchmarkAggregate AggregateRaiseDomainEvent_FirstTime()
    {
        var aggregate = new BenchmarkAggregate(_guid1);
        aggregate.RecordEvent(_sampleEvent);
        return aggregate;
    }

    /// <summary>
    /// Records multiple domain events on an existing event buffer.
    /// </summary>
    /// <returns>The updated aggregate root instance.</returns>
    [Benchmark]
    public BenchmarkAggregate AggregateRaiseDomainEvent_Subsequent()
    {
        var aggregate = new BenchmarkAggregate(_guid1);
        aggregate.RecordEvent(_sampleEvent);
        aggregate.RecordEvent(_sampleEvent);
        return aggregate;
    }
}

/// <summary>
/// Represents a domain event evaluated in shared kernel benchmark scenarios.
/// </summary>
public sealed record BenchmarkDomainEvent : DomainEvent;

/// <summary>
/// Represents an entity evaluated in shared kernel benchmark scenarios.
/// </summary>
public sealed class BenchmarkEntity : Entity<Guid>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BenchmarkEntity"/> class.
    /// </summary>
    /// <param name="id">The unique identifier of the entity.</param>
    public BenchmarkEntity(Guid id) : base(id)
    {
    }
}

/// <summary>
/// Represents an aggregate root evaluated in shared kernel benchmark scenarios.
/// </summary>
public sealed class BenchmarkAggregate : AggregateRoot<Guid>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BenchmarkAggregate"/> class.
    /// </summary>
    /// <param name="id">The unique identifier of the aggregate.</param>
    public BenchmarkAggregate(Guid id) : base(id)
    {
    }

    /// <summary>
    /// Raises a domain event within the aggregate root.
    /// </summary>
    /// <param name="domainEvent">The domain event to record.</param>
    public void RecordEvent(DomainEvent domainEvent)
    {
        RaiseDomainEvent(domainEvent);
    }
}
