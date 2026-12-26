# Level 02 — Complete API Surface Explorer (`v5.0.0`)

> **Executable Source:** [`samples/EricksonLopez.SharedKernel.Showcase/Levels/Level02_ApiSurfaceExplorer.cs`](../../samples/EricksonLopez.SharedKernel.Showcase/Levels/Level02_ApiSurfaceExplorer.cs)

---

## Summary Across All 8 Packages

1. **`EricksonLopez.SharedKernel`**: `IEntity`, `IEntity<TId>`, `IEntityId`, `IEntityId<TSelf>`, `Entity<TId>`, `IHasDomainEvents`, `IAggregateRoot`, `AggregateRoot<TId>`, `IAuditableEntity`, `AuditableEntity<TId>`, `AuditableAggregateRoot<TId>`, `DomainEvent`, `DomainEventIdentityEqualityComparer`, `IDomainEventDispatcher`, `OperationTimeContext`.
2. **`EricksonLopez.SharedKernel.Persistence`**: `TableAttribute`, `ColumnAttribute`, `AuditAttribute`, `TenantScopedAttribute`, `AuditFieldType`, `EntityMetadata`, `PropertyMetadata`.
3. **`EricksonLopez.SharedKernel.Dapper`**: `DapperStrongIdRegistry`, `DapperBclTypeHandlerRegistry`, `StrongIdTypeHandler<TSelf, TValue>`, `EntityIdTypeHandler<TId>`, `DateOnlyTypeHandler`, `DateTimeOffsetTypeHandler`, `TimeOnlyTypeHandler`.
4. **`EricksonLopez.SharedKernel.EntityFrameworkCore`**: `DomainEventDispatchTiming`, `DomainEventsInterceptor`, `StrongIdValueConverter<TId, TValue>`, `EntityEqualityComparer<TId>`, `EntityEqualityComparer`, `SharedKernelModelConfigurationExtensions`, `SharedKernelEntityFrameworkServiceCollectionExtensions`.
5. **`EricksonLopez.SharedKernel.Json`**: `SharedKernelJsonModifiers`, `StrongIdJsonConverter<TSelf, TValue>`, `StrongIdJsonConverterFactory`.
6. **`EricksonLopez.SharedKernel.OpenTelemetry`**: `OpenTelemetryDomainEventDispatcher`, `SharedKernelInstrumentation`, `SharedKernelOpenTelemetryExtensions`.
7. **`EricksonLopez.SharedKernel.SourceGenerators` (`netstandard2.0`)**: `DapperRegistrationGenerator` and `MetadataSourceGenerator`.
8. **`EricksonLopez.SharedKernel.Testing`**: `DomainEventCollector`, `AggregateRootTestExtensions`.

See [API Inventory](api-inventory.md) for every type, overload, property, and invariant.
