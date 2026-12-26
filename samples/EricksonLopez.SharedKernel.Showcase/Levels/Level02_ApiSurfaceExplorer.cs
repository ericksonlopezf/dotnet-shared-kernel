// Copyright © Erickson Lopez. MIT License.

namespace EricksonLopez.SharedKernel.Showcase.Levels;

using System;
using System.Threading.Tasks;
using EricksonLopez.SharedKernel.Showcase.Support;

public sealed class Level02_ApiSurfaceExplorer : ILevel
{
    public int Number => 2;
    public string Title => "Complete API Surface Explorer";

    public ValueTask ExecuteAsync()
    {
        Showcase.PrintHeader($"Level {Number} — {Title}");

        Console.WriteLine("  Public Types & Contracts across the SharedKernel Suite (8 Packages):");
        Console.WriteLine("  ──────────────────────────────────────────────────────────────────────");
        Console.WriteLine("  [EricksonLopez.SharedKernel]");
        Console.WriteLine("    • IEntity / IEntity<TId>                — Marker and generic identity contracts");
        Console.WriteLine("    • IEntityId / IEntityId<TSelf>          — Guid-backed strongly-typed identifier contracts");
        Console.WriteLine("    • Entity<TId>                           — Base class with Type + ID equality and ==/!= operators");
        Console.WriteLine("    • IHasDomainEvents / IAggregateRoot     — DomainEvents, ClearDomainEvents, DrainDomainEvents, RequeueDomainEvents");
        Console.WriteLine("    • AggregateRoot<TId>                    — Lazy event buffer with PendingDomainEventsCount and atomic drain");
        Console.WriteLine("    • IAuditableEntity / AuditableEntity<TId> / AuditableAggregateRoot<TId>");
        Console.WriteLine("    • DomainEvent                           — Immutable UUIDv7 EventId and strict UTC OccurredAt (+ aliases)");
        Console.WriteLine("    • DomainEventIdentityEqualityComparer   — Identity-based comparer (Instance)");
        Console.WriteLine("    • IDomainEventDispatcher                — ValueTask DispatchAsync + fail-closed Dispatch DIM (ADR-031)");
        Console.WriteLine("    • OperationTimeContext                  — Ambient AsyncLocal UTC timestamp scopes");
        Console.WriteLine();
        Console.WriteLine("  [EricksonLopez.SharedKernel.Persistence]");
        Console.WriteLine("    • TableAttribute, ColumnAttribute, AuditAttribute, TenantScopedAttribute, AuditFieldType");
        Console.WriteLine("    • EntityMetadata & PropertyMetadata     — Zero-reflection schema descriptors and typed accessors");
        Console.WriteLine();
        Console.WriteLine("  [EricksonLopez.SharedKernel.Dapper]");
        Console.WriteLine("    • DapperStrongIdRegistry                — Register<TSelf, TValue>(), RegisterFromAssembly*, RegisterByConvention");
        Console.WriteLine("    • DapperBclTypeHandlerRegistry          — RegisterAll() for DateOnly, DateTimeOffset, TimeOnly");
        Console.WriteLine("    • StrongIdTypeHandler<TSelf, TValue> & EntityIdTypeHandler<TId>");
        Console.WriteLine();
        Console.WriteLine("  [EricksonLopez.SharedKernel.EntityFrameworkCore]");
        Console.WriteLine("    • DomainEventsInterceptor               — SaveChangesInterceptor (AfterCommit / BeforeCommit, Collect/Clear/Drain)");
        Console.WriteLine("      ├─ .SavingChanges() / .SavedChanges() — Sync path invokes IDomainEventDispatcher.Dispatch (ADR-031)");
        Console.WriteLine("      └─ .SavingChangesAsync() / .SavedChangesAsync() — Preferred async interception path");
        Console.WriteLine("    • StrongIdValueConverter<TId, TValue>   — Three constructors for IStrongId<TId, TValue>");
        Console.WriteLine("    • EntityEqualityComparer<TId>           — Proxy-aware EF Core entity equality comparer");
        Console.WriteLine("    • SharedKernelModelConfigurationExtensions & SharedKernelEntityFrameworkServiceCollectionExtensions");
        Console.WriteLine();
        Console.WriteLine("  [EricksonLopez.SharedKernel.Json]");
        Console.WriteLine("    • SharedKernelJsonModifiers             — IgnoreLegacyDomainEventAliases (Native AOT safe)");
        Console.WriteLine("    • StrongIdJsonConverter<TSelf, TValue>  — Read, Write, ReadAsPropertyName, WriteAsPropertyName");
        Console.WriteLine("    • StrongIdJsonConverterFactory          — Dynamic JsonConverterFactory (reflection-based, non-AOT)");
        Console.WriteLine();
        Console.WriteLine("  [EricksonLopez.SharedKernel.OpenTelemetry]");
        Console.WriteLine("    • OpenTelemetryDomainEventDispatcher    — IDomainEventDispatcher decorator with Activity & Metrics");
        Console.WriteLine("    • SharedKernelInstrumentation           — ActivitySource, Meter, Counters, Histograms, Attributes");
        Console.WriteLine("    • SharedKernelOpenTelemetryExtensions   — AddSharedKernelInstrumentation (Tracer & Meter)");
        Console.WriteLine();
        Console.WriteLine("  [EricksonLopez.SharedKernel.SourceGenerators] (netstandard2.0 Roslyn Analyzer)");
        Console.WriteLine("    • DapperRegistrationGenerator           — [GenerateDapperStrongIdRegistrations] -> RegisterAllGeneratedStrongIds()");
        Console.WriteLine("    • MetadataSourceGenerator               — Emits GeneratedMetadataRegistry.GetAllRawMetadata()");
        Console.WriteLine();
        Console.WriteLine("  [EricksonLopez.SharedKernel.Testing]");
        Console.WriteLine("    • DomainEventCollector                  — CollectFrom, OfType<TEvent>, ExpectEvent<TEvent>, Reset");
        Console.WriteLine("    • AggregateRootTestExtensions           — CollectEvents() for AggregateRoot<TId> and IHasDomainEvents");
        Console.WriteLine();

        return ValueTask.CompletedTask;
    }
}
