// Copyright © Erickson Lopez. MIT License.

namespace EricksonLopez.SharedKernel.Showcase.Levels;

using System;
using System.Threading.Tasks;
using EricksonLopez.SharedKernel.Showcase.Support;

public sealed class Level00_Conceptual : ILevel
{
    public int Number => 0;
    public string Title => "Conceptual Overview & Architectural Principles";

    public ValueTask ExecuteAsync()
    {
        Showcase.PrintHeader($"Level {Number} — {Title}");

        Console.WriteLine("""
          What is EricksonLopez.SharedKernel?
          ────────────────────────────────────
          EricksonLopez.SharedKernel is a minimal, sub-nanosecond, Tier 0 foundation library
          providing pure, zero-dependency Domain-Driven Design (DDD) domain primitives for .NET.
          It standardizes the core domain contracts: Entity identity, Aggregate Root
          transactional boundaries, Strongly-Typed Identifiers, and Domain Event lifecycles.

          The Ecosystem Suite (8 Packages):
          ─────────────────────────────────
          • EricksonLopez.SharedKernel                    — Pure domain primitives (Entity, AggregateRoot, DomainEvent, IEntityId, OperationTimeContext)
          • EricksonLopez.SharedKernel.Persistence        — Compile-time schema metadata attributes ([Table], [Column], [Audit], [TenantScoped])
          • EricksonLopez.SharedKernel.Dapper             — Zero-reflection Dapper TypeHandlers and AOT bulk registries
          • EricksonLopez.SharedKernel.EntityFrameworkCore — DomainEventsInterceptor, StrongIdValueConverter, EntityEqualityComparer
          • EricksonLopez.SharedKernel.Json               — System.Text.Json AOT contract modifiers and IStrongId converters
          • EricksonLopez.SharedKernel.OpenTelemetry      — ActivitySource spans, metrics counters, duration histograms, dispatcher decorator
          • EricksonLopez.SharedKernel.SourceGenerators   — Roslyn Incremental Generators for Dapper AOT bindings & Persistence metadata
          • EricksonLopez.SharedKernel.Testing            — DomainEventCollector, fluent aggregate root assertions

          What problem does it solve?
          ───────────────────────────
          1. Primitive Obsession: Eliminates raw primitive IDs (Guid, int, string, long) via IStrongId<TSelf, TValue>.
          2. Identity & Boundary Confusion: Isolates Entities (Entity<TId>) from Aggregate Roots (AggregateRoot<TId>).
          3. Leaky Event Lifecycles: Enforces that only Aggregate Roots can record Domain Events, and transfers
             ownership atomically via IHasDomainEvents.DrainDomainEvents().
          4. Hydration Overhead: Guarantees 0 B heap allocations when reading aggregates from persistence without raising events.
          5. Native AOT Violations: Enforces zero runtime reflection, zero IL emission, and full trimming compatibility.

          Intentionally Discarded Responsibilities (Boundary Guards):
          ──────────────────────────────────────────────────────────
          ✗ No generic repository / generic Unit of Work (persistence ignorance belongs in Infrastructure)
          ✗ No in-process mediator or pub-sub bus in Tier 0 (application orchestration belongs in Tier 2)
          ✗ No Result Pattern or Error records in Core (separated into dedicated EricksonLopez.Result)
          ✗ No ValueObject base class in Core (extracted to EricksonLopez.DomainPrimitives per ADR-017)
        """);

        return ValueTask.CompletedTask;
    }
}
