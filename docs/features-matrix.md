# Features & Target Framework Compatibility Matrix (`v5.0.0`)

---

## 1. Package Inventory & Core Types

### 1. `EricksonLopez.SharedKernel` (`L0-Core`)
- `IEntity` & `IEntity<TId>`: Non-generic marker and generic `Id` entity contract.
- `IEntityId` & `IEntityId<TSelf>`: `Guid`-backed strongly-typed identifier contracts.
- `Entity<TId>`: Abstract base class with runtime type + identity equality (`==`/`!=`, `BC-019` `string` guards).
- `IHasDomainEvents` & `IAggregateRoot`: Polymorphic event inspection (`DomainEvents`), clearing (`ClearDomainEvents`), atomic draining (`DrainDomainEvents`), and rollback restoration (`RequeueDomainEvents`).
- `AggregateRoot<TId>`: Lazy-buffered aggregate root (`0 B` on read-only hydration, `Interlocked.Exchange` atomic drain).
- `DomainEvent` & `DomainEventIdentityEqualityComparer`: Immutable UTC domain event base record (`EventId` UUIDv7, `BC-018` UTC enforcement).
- `IDomainEventDispatcher`: Async/sync domain event dispatcher port (`DispatchAsync` + fail-closed `Dispatch` DIM per `ADR-031`).
- `OperationTimeContext`: Ambient `AsyncLocal` timestamp scope (scheduled for `System.TimeProvider` migration in `v6.0.0`).
- `IAuditableEntity`, `AuditableEntity<TId>`, `AuditableAggregateRoot<TId>`: Built-in audit/soft-delete base types (scheduled for `v6.0.0` extraction per `ADR-020`/`ADR-023`).

### 2. `EricksonLopez.SharedKernel.Persistence` (`L0.5-Metadata`)
- `[Table]`, `[Column]`, `[Audit]` (`AuditFieldType`), `[TenantScoped]` declarative attributes.
- `EntityMetadata` & `PropertyMetadata`: Pre-indexed compile-time entity and property descriptors (`ADR-037`).

### 3. `EricksonLopez.SharedKernel.SourceGenerators` (`L0.5-Compiler`)
- `DapperRegistrationGenerator`: Emits `GeneratedDapperStrongIdRegistryExtensions.RegisterAllGeneratedStrongIds()` for `IStrongId<,>` types.
- `MetadataSourceGenerator`: Emits `GeneratedMetadataRegistry.GetAllRawMetadata()` for `Entity`/`AggregateRoot`/`IEntity`/`IAggregateRoot` types.

### 4. `EricksonLopez.SharedKernel.Dapper` (`L3-Adapter`)
- `DapperStrongIdRegistry` (`Register<,>`, `RegisterFromAssembly*`, `RegisterByConvention`).
- `StrongIdTypeHandler<TSelf, TValue>` (for `IStrongId<,>`) and `EntityIdTypeHandler<TId>` (for `IEntityId<TId>`).
- `DapperBclTypeHandlerRegistry` (`DateOnlyTypeHandler`, `DateTimeOffsetTypeHandler`, `TimeOnlyTypeHandler`).

### 5. `EricksonLopez.SharedKernel.EntityFrameworkCore` (`L3-Adapter`)
- `DomainEventsInterceptor` (`AfterCommit` default / `BeforeCommit`, `CollectEvents`, `ClearEvents`, `CollectAndDrainEvents`).
- `StrongIdValueConverter<TId, TValue>` and `SharedKernelModelConfigurationExtensions` (`ConfigureStrongId<,>`, `ConfigureStrongIdsFromAssembly*`, `IgnoreDomainEvents`).
- `EntityEqualityComparer<TId>` / `EntityEqualityComparer` (proxy-aware equality per `ADR-015`).
- `SharedKernelEntityFrameworkServiceCollectionExtensions`.

### 6. `EricksonLopez.SharedKernel.Json` (`L3-Adapter`)
- `SharedKernelJsonModifiers.IgnoreLegacyDomainEventAliases` (AOT-safe contract modifier).
- `StrongIdJsonConverter<TSelf, TValue>` and `StrongIdJsonConverterFactory` (`[RequiresDynamicCode]` / `[RequiresUnreferencedCode]`).

### 7. `EricksonLopez.SharedKernel.OpenTelemetry` (`L3-Adapter`)
- `OpenTelemetryDomainEventDispatcher`, `SharedKernelInstrumentation`, and `SharedKernelOpenTelemetryExtensions`.

### 8. `EricksonLopez.SharedKernel.Testing` (`Test-SDK`)
- `DomainEventCollector` and `AggregateRootTestExtensions`.

---

## 2. Target Frameworks & Native AOT Matrix

| Package | Target Framework | Native AOT | Trimmable | Notes |
|---|:---:|:---:|:---:|---|
| `EricksonLopez.SharedKernel` | `net10.0` | ✅ | ✅ | `EricksonLopez.Events.Contracts 3.0.0` only |
| `EricksonLopez.SharedKernel.Persistence` | `net10.0` | ✅ | ✅ | Zero-reflection metadata descriptors |
| `EricksonLopez.SharedKernel.SourceGenerators` | `netstandard2.0` | N/A | N/A | Compile-time Roslyn generator (`DevelopmentDependency`) |
| `EricksonLopez.SharedKernel.Dapper` | `net10.0` | ⚠️ | ⚠️ | Explicit `Register<,>`, `EntityIdTypeHandler<TId>`, and BCL handlers are AOT-safe; assembly/convention scanners require dynamic code |
| `EricksonLopez.SharedKernel.EntityFrameworkCore` | `net10.0` | ⚠️ | ⚠️ | `ConfigureStrongId<,>` is AOT-safe; assembly scanners require dynamic code |
| `EricksonLopez.SharedKernel.Json` | `net10.0` | ✅ | ✅ | `IsAotCompatible=true` (`SharedKernelJsonModifiers` is AOT-safe; `StrongIdJsonConverter*` carry `[RequiresDynamicCode]`/`[RequiresUnreferencedCode]`) |
| `EricksonLopez.SharedKernel.OpenTelemetry` | `net10.0` | ✅ | ✅ | BCL `ActivitySource` & `Meter` |
| `EricksonLopez.SharedKernel.Testing` | `net10.0` | ✅ | ✅ | Framework-agnostic test SDK |
