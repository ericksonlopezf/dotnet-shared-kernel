# Level 04 — Entity Framework Core Integration & Interceptor Pipeline (`v5.0.0`)

> **Executable Source:** [`samples/EricksonLopez.SharedKernel.Showcase/Levels/Level04_EntityFrameworkCore.cs`](../../samples/EricksonLopez.SharedKernel.Showcase/Levels/Level04_EntityFrameworkCore.cs)

---

## Scenarios Demonstrated

1. **`DomainEventsInterceptor` with `SaveChangesAsync`**:
   - Registers `IDomainEventDispatcher` and `services.AddSharedKernelDomainEventsInterceptor()`.
   - `ShowcaseDbContext` uses `ConfigureStrongId<CustomerId, Guid>()` and `modelBuilder.IgnoreDomainEvents()`.
   - `await dbContext.SaveChangesAsync()` automatically drains and dispatches pending domain events after commit (`AfterCommit`, `BC-016`).
2. **Generic DI Overload**:
   - `services.AddSharedKernelDomainEventsInterceptor<NullDomainEventDispatcher>()` registers both `IDomainEventDispatcher` and `ISaveChangesInterceptor`.
3. **Manual Static Drain (`DomainEventsInterceptor.CollectAndDrainEvents`)**:
   - Extracts pending events from all tracked `IHasDomainEvents` entities without saving.
4. **Synchronous `SaveChanges()` Warning (`ADR-031` / `BC-017`)**:
   - Demonstrates synchronous `SavingChanges` using an explicit `IDomainEventDispatcher.Dispatch` implementation (noting the default `NotSupportedException` guard against sync-over-async deadlocks).
5. **`StrongIdValueConverter<TId, TValue>` Constructors**:
   - Exercises `()`, `(ConverterMappingHints?)`, and `(Func<TValue, TId>, ConverterMappingHints?)`.
6. **Assembly Scanning Conventions (Non-AOT)**:
   - Demonstrates `ConfigureStrongIdsFromAssembly` and `ConfigureStrongIdsFromAssemblies` in `AdvancedShowcaseDbContext`, guarded by `RuntimeFeature.IsDynamicCodeSupported`.
