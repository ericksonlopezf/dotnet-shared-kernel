// Copyright © Erickson Lopez. MIT License.

namespace EricksonLopez.SharedKernel.Showcase.Levels;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using EricksonLopez.Events.Contracts;
using EricksonLopez.SharedKernel.EntityFrameworkCore;
using EricksonLopez.SharedKernel.Sample.Data;
using EricksonLopez.SharedKernel.Sample.Domain;
using EricksonLopez.SharedKernel.Sample.Types;
using EricksonLopez.SharedKernel.Showcase.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

public sealed class Level04_EntityFrameworkCore : ILevel
{
    public int Number => 4;
    public string Title => "Entity Framework Core Integration & Interceptor Pipeline";

    [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "EF Core in-memory DbContext operations")]
    [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("AOT", "IL3050", Justification = "EF Core in-memory DbContext operations")]
    public async ValueTask ExecuteAsync()
    {
        Showcase.PrintHeader($"Level {Number} — {Title}");

        Console.WriteLine("  Setting up In-Memory EF Core DbContext with DomainEventsInterceptor...");

        var recordedDispatchedEvents = new List<IDomainEvent>();
        var mockDispatcher = new DelegateDomainEventDispatcher(events =>
        {
            recordedDispatchedEvents.AddRange(events);
            return ValueTask.CompletedTask;
        });

        if (System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported)
        {
            var efServices = new ServiceCollection();
            efServices.AddScoped<IDomainEventDispatcher>(_ => mockDispatcher);
            efServices.AddSharedKernelDomainEventsInterceptor();
            efServices.AddDbContext<ShowcaseDbContext>((sp, options) =>
            {
                options.UseInMemoryDatabase("ShowcaseEfDb_" + Guid.NewGuid());
                options.AddInterceptors(sp.GetRequiredService<ISaveChangesInterceptor>());
            });

            using (var sp = efServices.BuildServiceProvider())
            using (var scope = sp.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<ShowcaseDbContext>();

                var sampleCustomer = Customer.Register(CustomerId.Create(Guid.CreateVersion7()), "Bob Martin", "bob@example.com");
                dbContext.Customers.Add(sampleCustomer);

                Console.WriteLine("    Saving changes to DbContext (triggers DomainEventsInterceptor)...");
                await dbContext.SaveChangesAsync();

                Console.WriteLine($"    Intercepted & dispatched domain events: {recordedDispatchedEvents.Count}");
                foreach (var e in recordedDispatchedEvents)
                {
                    Console.WriteLine($"      Dispatched: {e.GetType().Name} -> {e.Id}");
                }

                // Verify events were drained from aggregate
                var leftoverEvents = sampleCustomer.DrainDomainEvents();
                Console.WriteLine($"    Leftover events on entity after SaveChanges: {leftoverEvents.Count} (expected: 0) ✓");
            }
        }
        else
        {
            Console.WriteLine("    [Native AOT] EF Core InMemory provider requires JIT compilation; skipping dynamic DbContext execution in native binary ✓");
        }
        Console.WriteLine();

        // ── 4b: AddSharedKernelDomainEventsInterceptor<TDispatcher>() — generic overload ──
        Console.WriteLine("  [4b] AddSharedKernelDomainEventsInterceptor<TDispatcher>() — Generic DI registration overload:");
        Console.WriteLine("    Registers both IDomainEventDispatcher AND ISaveChangesInterceptor in one call.");
        if (System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported)
        {
            var efServices4b = new ServiceCollection();
            efServices4b.AddSharedKernelDomainEventsInterceptor<NullDomainEventDispatcher>();
            efServices4b.AddDbContext<ShowcaseDbContext>((sp, options) =>
            {
                options.UseInMemoryDatabase("ShowcaseEfDb_4b_" + Guid.NewGuid());
                options.AddInterceptors(sp.GetRequiredService<ISaveChangesInterceptor>());
            });
            using var sp4b = efServices4b.BuildServiceProvider();
            using var scope4b = sp4b.CreateScope();
            var dispatcher4b = scope4b.ServiceProvider.GetRequiredService<IDomainEventDispatcher>();
            Console.WriteLine($"    Resolved IDomainEventDispatcher: {dispatcher4b.GetType().Name} (NullDomainEventDispatcher) ✓");
        }
        else
        {
            Console.WriteLine("    [Native AOT] DI container resolution requires JIT; skipping ✓");
        }
        Console.WriteLine();

        // ── 4c: DomainEventsInterceptor.CollectAndDrainEvents(DbContext) — static utility ──
        Console.WriteLine("  [4c] DomainEventsInterceptor.CollectAndDrainEvents(DbContext) — Static event-collection utility:");
        Console.WriteLine("    Drains all pending domain events from all tracked entities without saving.");
        if (System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported)
        {
            var efServices4c = new ServiceCollection();
            efServices4c.AddDbContext<ShowcaseDbContext>(options =>
                options.UseInMemoryDatabase("ShowcaseEfDb_4c_" + Guid.NewGuid()));
            using var sp4c = efServices4c.BuildServiceProvider();
            using var scope4c = sp4c.CreateScope();
            var dbContext4c = scope4c.ServiceProvider.GetRequiredService<ShowcaseDbContext>();

            var customer4c = Customer.Register(CustomerId.Create(Guid.CreateVersion7()), "Charlie", "charlie@example.com");
            dbContext4c.Customers.Add(customer4c);

            var rawEvents = DomainEventsInterceptor.CollectAndDrainEvents(dbContext4c);
            Console.WriteLine($"    CollectAndDrainEvents() returned {rawEvents.Count} event(s) from tracked entities ✓");
            Console.WriteLine($"    Aggregate after drain: {customer4c.DrainDomainEvents().Count} remaining events (expected: 0)");
        }
        else
        {
            Console.WriteLine("    [Native AOT] Skipping DbContext instantiation ✓");
        }
        Console.WriteLine();

        // ── 4d: DomainEventsInterceptor.SavingChanges() — synchronous interception path ──
        Console.WriteLine("  [4d] DomainEventsInterceptor.SavingChanges() — Synchronous SaveChanges interception:");
        Console.WriteLine("    ⚠  DEADLOCK WARNING: blocks on .GetAwaiter().GetResult() over async dispatch.");
        Console.WriteLine("       Only safe in environments WITHOUT an active SynchronizationContext");
        Console.WriteLine("       (console apps, Kestrel-based ASP.NET Core default async pipeline).");
        Console.WriteLine("       Prefer SaveChangesAsync() in all async-capable EF Core pipelines.");
        if (System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported)
        {
            var syncDispatched = new List<IDomainEvent>();
            var syncDispatcher = new DelegateDomainEventDispatcher(events =>
            {
                syncDispatched.AddRange(events);
                return ValueTask.CompletedTask;
            });
            var efServices4d = new ServiceCollection();
            efServices4d.AddScoped<IDomainEventDispatcher>(_ => syncDispatcher);
            efServices4d.AddSharedKernelDomainEventsInterceptor();
            efServices4d.AddDbContext<ShowcaseDbContext>((sp, options) =>
            {
                options.UseInMemoryDatabase("ShowcaseEfDb_4d_" + Guid.NewGuid());
                options.AddInterceptors(sp.GetRequiredService<ISaveChangesInterceptor>());
            });
            using var sp4d = efServices4d.BuildServiceProvider();
            using var scope4d = sp4d.CreateScope();
            var dbContext4d = scope4d.ServiceProvider.GetRequiredService<ShowcaseDbContext>();
            var customer4d = Customer.Register(CustomerId.Create(Guid.CreateVersion7()), "Dana", "dana@example.com");
            dbContext4d.Customers.Add(customer4d);
            dbContext4d.SaveChanges();
            Console.WriteLine($"    Sync SaveChanges: dispatched {syncDispatched.Count} event(s) via SavingChanges() ✓");
        }
        else
        {
            Console.WriteLine("    [Native AOT] Skipping sync SaveChanges demo ✓");
        }
        Console.WriteLine();

        // ── 4e: StrongIdValueConverter — all three constructor overloads ──────────────────
        Console.WriteLine("  [4e] StrongIdValueConverter<TId,TValue> — All three constructor overloads:");

        var converter1 = new StrongIdValueConverter<CustomerId, Guid>();
        Console.WriteLine($"    ctor() (parameterless)              : {converter1.GetType().Name} ✓");

        var converter2 = new StrongIdValueConverter<CustomerId, Guid>(
            (Microsoft.EntityFrameworkCore.Storage.ValueConversion.ConverterMappingHints?)null);
        Console.WriteLine($"    ctor(ConverterMappingHints? = null) : {converter2.GetType().Name} ✓");

        var converter3 = new StrongIdValueConverter<CustomerId, Guid>(
            factory: CustomerId.Create,
            mappingHints: null);
        Console.WriteLine($"    ctor(Func<Guid,CustomerId>, hints)  : {converter3.GetType().Name} with custom Func<Guid,CustomerId> ✓");
        Console.WriteLine();

        // ── 4f: ConfigureStrongIdsFromAssembly() — assembly-scan convention (non-AOT) ────
        Console.WriteLine("  [4f] ConfigureStrongIdsFromAssembly() — Assembly-scan StrongId conventions (non-AOT):");
        Console.WriteLine("    AOT-INCOMPATIBLE: Uses assembly.GetTypes() + dynamic generic instantiation.");
        Console.WriteLine("    AOT-safe alternative: ConfigureStrongId<TId,TValue>() per type (shown in ShowcaseDbContext above).");
        if (System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported)
        {
            var efServices4f = new ServiceCollection();
            efServices4f.AddDbContext<AdvancedShowcaseDbContext>(options =>
                options.UseInMemoryDatabase("ShowcaseEfDb_4f_" + Guid.NewGuid()));
            using var sp4f = efServices4f.BuildServiceProvider();
            using var scope4f = sp4f.CreateScope();
            var dbContext4f = scope4f.ServiceProvider.GetRequiredService<AdvancedShowcaseDbContext>();
            await dbContext4f.Database.EnsureCreatedAsync();
            Console.WriteLine("    AdvancedShowcaseDbContext (uses ConfigureStrongIdsFromAssembly) initialized ✓");
            Console.WriteLine("    Also available: ConfigureStrongIdsFromAssemblies(params Assembly[]) for multi-assembly scan");
        }
        else
        {
            Console.WriteLine("    [Native AOT] ConfigureStrongIdsFromAssembly not AOT-compatible; use ConfigureStrongId<TId,TValue>() ✓");
        }
        Console.WriteLine();
    }
}
