// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using EricksonLopez.Events.Contracts;

namespace EricksonLopez.SharedKernel;

/// <summary>
/// Defines the contract for domain objects capable of recording and releasing domain events.
/// </summary>
/// <remarks>
/// Implementations represent single-threaded transactional unit-of-work boundaries. Event recording and clearing
/// are not required to be thread-safe; <see cref="DrainDomainEvents"/> detaches buffered events for single-consumer dispatch.
/// </remarks>
public interface IHasDomainEvents
{
    /// <summary>
    /// Gets a read-only view of pending domain events recorded by this instance without clearing them.
    /// </summary>
    IReadOnlyList<IDomainEvent> DomainEvents { get; }

    /// <summary>
    /// Clears all pending domain events recorded by this instance without returning them.
    /// </summary>
    void ClearDomainEvents() => DrainDomainEvents();

    /// <summary>
    /// Transfers and clears all pending domain events recorded by this instance.
    /// </summary>
    /// <returns>
    /// A read-only collection of pending domain events in emission order, or an empty collection if no events were recorded.
    /// </returns>
    IReadOnlyList<IDomainEvent> DrainDomainEvents();

    /// <summary>
    /// Re-queues previously drained domain events back into this instance, typically during transactional rollback.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Implementing types must explicitly handle restoring drained events. The default interface method throws
    /// <see cref="NotSupportedException"/> to prevent silent event loss during transactional rollback.
    /// </para>
    /// </remarks>
    /// <param name="events">The domain events to restore.</param>
    /// <exception cref="NotSupportedException">The implementing type does not implement event restoration.</exception>
    void RequeueDomainEvents(IEnumerable<IDomainEvent> events) =>
        throw new NotSupportedException(
            $"RequeueDomainEvents is not supported by {GetType().FullName}. " +
            "Implementing types must explicitly implement event restoration to prevent silent event loss on rollback.");
}

