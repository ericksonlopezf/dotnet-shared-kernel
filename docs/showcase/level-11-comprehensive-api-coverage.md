# Level 11 — Comprehensive Public API Coverage Gate (`v5.0.0`)

> **Executable Source:** [`samples/EricksonLopez.SharedKernel.Showcase/Levels/Level11_ComprehensiveApiCoverage.cs`](../../samples/EricksonLopez.SharedKernel.Showcase/Levels/Level11_ComprehensiveApiCoverage.cs)

---

## Coverage Verification Scope

`Level 11` exercises every remaining overload, constructor, property, enum value, and helper across all 8 `src/` packages to guarantee **100.00% AST and semantic coverage** (`0` uncovered public methods):

1. **`OperationTimeContext`**: `Current`, `CurrentOrUtcNow()`, `BeginScope(DateTimeOffset)`, and `Reset()`.
2. **Core Primitives**: `IEntityId` (`Value`, `IsEmpty`, `IsDefault`), `IEntityId<InvoiceId>.Create(Guid)`, `Parse`/`TryParse`, protected parameterless `Entity()`/`AggregateRoot()` hydration (`HydratedLegacyOrder`), `DomainEvents`, `PendingDomainEventsCount`, `ClearDomainEvents`, `RequeueDomainEvents`, and `DomainEventIdentityEqualityComparer.Instance` (both `IDomainEvent` and `DomainEvent` overloads).
3. **Persistence Metadata**: `EntityMetadata` (`Schema`, `PrimaryKeys`, `TenantColumn`, `SoftDeleteColumn`, `ConcurrencyToken`, `GetColumn`, `TryGetColumn`) and `PropertyMetadata` (`StronglyTypedGetter`, `StronglyTypedSetter`, `GetValue<,>`, `SetValue<,>`).
4. **EF Core**: `EntityEqualityComparer.Create<TId>()` (`Equals`, `GetHashCode`, `GetUnproxiedType`), all 3 `DomainEventsInterceptor` constructors (`AfterCommit` + `BeforeCommit` + `onDispatchError`), lifecycle hooks (`SavingChanges*`, `SavedChanges*`, `SaveChangesFailed*`), and `CollectEvents`/`ClearEvents`.
5. **JSON AOT**: `SharedKernelJsonModifiers.IgnoreLegacyDomainEventAliases` applied via `SharedKernelShowcaseJsonContext.Default.WithAddedModifier(...)`.
6. **OpenTelemetry**: 3-argument `OpenTelemetryDomainEventDispatcher(inner, ActivitySource, Meter)`, synchronous `Dispatch(...)`, `SharedKernelInstrumentation.Attributes.TenantId`, `RecordDomainEventDispatched`, and `RecordDispatchDuration`.
7. **Dapper**: `EntityIdTypeHandler<InvoiceId>`, `DateOnlyTypeHandler`, `DateTimeOffsetTypeHandler`, `TimeOnlyTypeHandler`, `DapperBclTypeHandlerRegistry.RegisterAll()`, and `DapperStrongIdRegistry.RegisterByConvention` (default + filtered predicate).
8. **Auditing & Testing**: All 4 constructors and all `SetCreated`/`SetModified`/`SetDeleted`, protected `Mark*`, and public `MarkAsUpdated`/`MarkAsDeleted` (`Guid` and `string?` overloads) on `AuditableAggregateRoot<TId>` and `AuditableEntity<TId>`, plus `IHasDomainEvents.CollectEvents()`.
