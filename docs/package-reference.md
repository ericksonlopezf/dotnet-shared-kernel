# Package Reference & Dependency Hierarchy (`v5.0.0`)

---

## 1. NuGet Packages (`EricksonLopez.SharedKernel.slnx`)

| Package | Description | Direct Dependencies |
|---|---|---|
| [`EricksonLopez.SharedKernel`](https://www.nuget.org/packages/EricksonLopez.SharedKernel) | Tier-0 DDD building blocks (`Entity<TId>`, `AggregateRoot<TId>`, `DomainEvent`, `IHasDomainEvents`, `IEntityId<TSelf>`, `IDomainEventDispatcher`, `OperationTimeContext`, `Auditable*`) | `EricksonLopez.Events.Contracts` (`3.0.0`, zero third-party deps) |
| [`EricksonLopez.SharedKernel.Persistence`](https://github.com/ericksonlopezf/dotnet-shared-kernel/tree/main/src/EricksonLopez.SharedKernel.Persistence) | *(Prepared v5.0.0 Candidate — Not yet published on NuGet.org)* Compile-time persistence attributes (`[Table]`, `[Column]`, `[Audit]`, `[TenantScoped]`) and `EntityMetadata`/`PropertyMetadata` | `EricksonLopez.SharedKernel` |
| [`EricksonLopez.SharedKernel.SourceGenerators`](https://www.nuget.org/packages/EricksonLopez.SharedKernel.SourceGenerators) | Roslyn incremental source generators (`DapperRegistrationGenerator`, `MetadataSourceGenerator`) | `Microsoft.CodeAnalysis.CSharp` (`5.9.0`), `Microsoft.CodeAnalysis.Analyzers` (`5.9.0`) (`PrivateAssets=all`) |
| [`EricksonLopez.SharedKernel.Dapper`](https://www.nuget.org/packages/EricksonLopez.SharedKernel.Dapper) | Dapper TypeHandlers (`StrongIdTypeHandler<,>`, `EntityIdTypeHandler<TId>`, `DateOnly*`, `DateTimeOffset*`, `TimeOnly*`) & registries | `EricksonLopez.SharedKernel`, `EricksonLopez.DomainPrimitives.Abstractions` (`4.0.0`), `Dapper` (`2.1.86`) |
| [`EricksonLopez.SharedKernel.EntityFrameworkCore`](https://www.nuget.org/packages/EricksonLopez.SharedKernel.EntityFrameworkCore) | EF Core `DomainEventsInterceptor`, `StrongIdValueConverter<,>`, `EntityEqualityComparer`, model & DI extensions | `EricksonLopez.SharedKernel`, `EricksonLopez.DomainPrimitives.Abstractions` (`4.0.0`), `Microsoft.EntityFrameworkCore` (`10.0.12`), `Microsoft.Extensions.DependencyInjection.Abstractions` (`10.0.12`) |
| [`EricksonLopez.SharedKernel.Json`](https://www.nuget.org/packages/EricksonLopez.SharedKernel.Json) | `SharedKernelJsonModifiers` (AOT-safe) and `StrongIdJsonConverter<,>` / `StrongIdJsonConverterFactory` | `EricksonLopez.SharedKernel`, `EricksonLopez.DomainPrimitives.Abstractions` (`4.0.0`) |
| [`EricksonLopez.SharedKernel.OpenTelemetry`](https://www.nuget.org/packages/EricksonLopez.SharedKernel.OpenTelemetry) | `OpenTelemetryDomainEventDispatcher`, `SharedKernelInstrumentation`, and tracing/metrics builder extensions | `EricksonLopez.SharedKernel`, `OpenTelemetry.Api` (`1.19.0`), `Microsoft.Extensions.DependencyInjection.Abstractions` (`10.0.12`) |
| [`EricksonLopez.SharedKernel.Testing`](https://www.nuget.org/packages/EricksonLopez.SharedKernel.Testing) | Framework-agnostic `DomainEventCollector` and `AggregateRootTestExtensions` | `EricksonLopez.SharedKernel` |
