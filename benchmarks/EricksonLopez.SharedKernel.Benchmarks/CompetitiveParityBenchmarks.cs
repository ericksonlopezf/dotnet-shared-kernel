// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using BenchmarkDotNet.Attributes;
using EricksonLopez.SharedKernel;

namespace EricksonLopez.SharedKernel.Benchmarks;

/// <summary>
/// Comparative benchmarks measuring entity equality comparison performance
/// against simulated competitive architecture patterns (Ardalis.SharedKernel v5.0.0).
/// </summary>
[MemoryDiagnoser]
[RankColumn]
public class EntityComparisonBenchmarks
{
    private readonly Guid _id1 = Guid.NewGuid();
    private readonly Guid _id2 = Guid.NewGuid();

    private readonly BenchmarkEntity _elEntity1;
    private readonly BenchmarkEntity _elEntitySame;
    private readonly BenchmarkEntity _elEntityDiff;

    private readonly ArdalisSimulatedEntity _ardalisEntity1;
    private readonly ArdalisSimulatedEntity _ardalisEntitySame;
    private readonly ArdalisSimulatedEntity _ardalisEntityDiff;

    /// <summary>
    /// Initializes benchmark entities and simulated competitor instances.
    /// </summary>
    public EntityComparisonBenchmarks()
    {
        _elEntity1 = new BenchmarkEntity(_id1);
        _elEntitySame = new BenchmarkEntity(_id1);
        _elEntityDiff = new BenchmarkEntity(_id2);

        _ardalisEntity1 = new ArdalisSimulatedEntity { Id = _id1 };
        _ardalisEntitySame = new ArdalisSimulatedEntity { Id = _id1 };
        _ardalisEntityDiff = new ArdalisSimulatedEntity { Id = _id2 };
    }

    /// <summary>
    /// Evaluates equality comparison on simulated competitor entity with matching identifier.
    /// </summary>
    /// <returns><see langword="true"/> if both entities are equal; otherwise, <see langword="false"/>.</returns>
    [Benchmark(Baseline = true)]
    public bool Ardalis_EntityEquality_SameId()
    {
        return _ardalisEntity1.Equals(_ardalisEntitySame);
    }

    /// <summary>
    /// Evaluates equality comparison on EricksonLopez entity with matching identifier.
    /// </summary>
    /// <returns><see langword="true"/> if both entities are equal; otherwise, <see langword="false"/>.</returns>
    [Benchmark]
    public bool EricksonLopez_EntityEquality_SameId()
    {
        return _elEntity1.Equals(_elEntitySame);
    }

    /// <summary>
    /// Evaluates equality comparison on simulated competitor entity with different identifier.
    /// </summary>
    /// <returns><see langword="true"/> if both entities are equal; otherwise, <see langword="false"/>.</returns>
    [Benchmark]
    public bool Ardalis_EntityEquality_DifferentId()
    {
        return _ardalisEntity1.Equals(_ardalisEntityDiff);
    }

    /// <summary>
    /// Evaluates equality comparison on EricksonLopez entity with different identifier.
    /// </summary>
    /// <returns><see langword="true"/> if both entities are equal; otherwise, <see langword="false"/>.</returns>
    [Benchmark]
    public bool EricksonLopez_EntityEquality_DifferentId()
    {
        return _elEntity1.Equals(_elEntityDiff);
    }
}

/// <summary>
/// Comparative benchmarks measuring aggregate root allocation during hydration and event draining.
/// </summary>
[MemoryDiagnoser]
[RankColumn]
public class AggregateHydrationBenchmarks
{
    private readonly Guid _id1 = Guid.NewGuid();
    private readonly BenchmarkDomainEvent _domainEvent = new();

    /// <summary>
    /// Hydrates simulated competitor aggregate root without domain events.
    /// </summary>
    /// <returns>A newly allocated <see cref="ArdalisSimulatedAggregateRoot"/> instance.</returns>
    [Benchmark(Baseline = true)]
    public ArdalisSimulatedAggregateRoot Ardalis_AggregateHydration_ZeroEvents()
    {
        // Eagerly allocates List<DomainEvent> in constructor
        return new ArdalisSimulatedAggregateRoot { Id = _id1 };
    }

    /// <summary>
    /// Hydrates EricksonLopez aggregate root without domain events demonstrating zero-allocation initialization.
    /// </summary>
    /// <returns>A newly allocated <see cref="BenchmarkAggregate"/> instance.</returns>
    [Benchmark]
    public BenchmarkAggregate EricksonLopez_AggregateHydration_ZeroEvents()
    {
        // Zero-allocation: lazy event buffer initialized to null
        return new BenchmarkAggregate(_id1);
    }

    /// <summary>
    /// Drains domain events from simulated competitor aggregate root.
    /// </summary>
    /// <returns>The count of drained events.</returns>
    [Benchmark]
    public int Ardalis_DrainEvents_WithEvents()
    {
        var agg = new ArdalisSimulatedAggregateRoot { Id = _id1 };
        agg.RegisterDomainEvent(new ArdalisSimulatedDomainEvent());
        var copy = new List<ArdalisSimulatedDomainEvent>(agg.DomainEvents);
        agg.ClearDomainEvents();
        return copy.Count;
    }

    /// <summary>
    /// Drains domain events from EricksonLopez aggregate root.
    /// </summary>
    /// <returns>The count of drained events.</returns>
    [Benchmark]
    public int EricksonLopez_DrainEvents_WithEvents()
    {
        var agg = new BenchmarkAggregate(_id1);
        agg.RecordEvent(_domainEvent);
        return agg.DrainDomainEvents().Count;
    }
}

#region Ardalis Simulated Baseline Types

/// <summary>
/// Represents a simulated competitor entity implementation for benchmark baseline comparison.
/// </summary>
public class ArdalisSimulatedEntity : IEquatable<ArdalisSimulatedEntity>
{
    /// <summary>
    /// Gets or sets the entity identifier.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Determines whether the specified entity is equal to the current entity.
    /// </summary>
    /// <param name="other">The other entity to compare.</param>
    /// <returns><see langword="true"/> if equal; otherwise, <see langword="false"/>.</returns>
    public bool Equals(ArdalisSimulatedEntity? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;
        return Id.Equals(other.Id);
    }

    /// <inheritdoc />
    public override bool Equals(object? obj) => Equals(obj as ArdalisSimulatedEntity);

    /// <inheritdoc />
    public override int GetHashCode() => Id.GetHashCode();
}

/// <summary>
/// Represents a simulated competitor domain event for benchmark baseline comparison.
/// </summary>
public class ArdalisSimulatedDomainEvent
{
    /// <summary>
    /// Gets the timestamp when the domain event occurred.
    /// </summary>
    public DateTime DateOccurred { get; protected set; } = DateTime.UtcNow;
}

/// <summary>
/// Represents a simulated competitor aggregate root for benchmark baseline comparison.
/// </summary>
public class ArdalisSimulatedAggregateRoot : ArdalisSimulatedEntity
{
    // Ardalis pattern: eager List allocation on every instance
    private readonly List<ArdalisSimulatedDomainEvent> _domainEvents = new();

    /// <summary>
    /// Gets the read-only collection of registered domain events.
    /// </summary>
    public IReadOnlyCollection<ArdalisSimulatedDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    /// <summary>
    /// Registers a domain event on the aggregate root.
    /// </summary>
    /// <param name="domainEvent">The domain event to register.</param>
    public void RegisterDomainEvent(ArdalisSimulatedDomainEvent domainEvent)
    {
        _domainEvents.Add(domainEvent);
    }

    /// <summary>
    /// Clears registered domain events from the aggregate root.
    /// </summary>
    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }
}

#endregion
