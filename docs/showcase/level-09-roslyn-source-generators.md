# Level 09 — Roslyn Incremental Source Generators (`v5.0.0`)

> **Executable Source:** [`samples/EricksonLopez.SharedKernel.Showcase/Levels/Level09_RoslynSourceGenerators.cs`](../../samples/EricksonLopez.SharedKernel.Showcase/Levels/Level09_RoslynSourceGenerators.cs)

---

## Scenarios Demonstrated

1. **`DapperRegistrationGenerator` (`[assembly: GenerateDapperStrongIdRegistrations]`)**:
   - Discovers every `IStrongId<TSelf, TValue>` implementation in the compilation (`CustomerId`, `OrderId`, `CustomerReferenceCode`, `SequenceNumber`, `DepartmentNumber`, `GeneratedArticleSku`, `ShowcaseGeneratedOrderId`) and emits `GeneratedDapperStrongIdRegistryExtensions.RegisterAllGeneratedStrongIds()`.
2. **`MetadataSourceGenerator` (`EricksonLopez.SharedKernel.Persistence.Generated`)**:
   - Discovers `TrackedInvoiceEntity` (decorated with `[Table("invoices", Schema = "billing")]`, `[TenantScoped]`, `[Column(..., IsPrimaryKey = true)]`, `[Audit(AuditFieldType.*)]`) and emits `GeneratedMetadataRegistry.GetAllRawMetadata()`.
   - Verifies compile-time `PrimaryKeys`, `TenantColumn`, `SoftDeleteColumn`, `ConcurrencyToken`, and zero-reflection `PropertyMetadata.GetValue<,>` / `SetValue<,>` delegates.
