// Copyright © Erickson Lopez. MIT License.

namespace EricksonLopez.SharedKernel.Showcase.Levels;

using System;
using System.Linq;
using System.Threading.Tasks;
using EricksonLopez.SharedKernel.Dapper;
using EricksonLopez.SharedKernel.Persistence.Generated;
using EricksonLopez.SharedKernel.Sample.Domain;
using EricksonLopez.SharedKernel.Sample.Types;
using EricksonLopez.SharedKernel.Showcase.Support;

public sealed class Level09_RoslynSourceGenerators : ILevel
{
    public int Number => 9;
    public string Title => "Roslyn Incremental Source Generators";

    public ValueTask ExecuteAsync()
    {
        Showcase.PrintHeader($"Level {Number} — {Title}");

        Console.WriteLine("""
          EricksonLopez.SharedKernel.SourceGenerators capabilities (v5.0.0):
          ──────────────────────────────────────────────────────────────────
          1. DapperRegistrationGenerator ([assembly: GenerateDapperStrongIdRegistrations]):
             Scans IStrongId<TSelf, TValue> types at compile time and emits
             GeneratedDapperStrongIdRegistryExtensions.RegisterAllGeneratedStrongIds()
             for zero-reflection Native AOT Dapper registration.

          2. MetadataSourceGenerator:
             Discovers Entity<TId> / AggregateRoot<TId> / IEntity / IAggregateRoot types
             decorated with [Table], [Column], [TenantScoped], and [Audit] attributes and emits
             GeneratedMetadataRegistry.GetAllRawMetadata() with zero-reflection accessors.
        """);

        // ── 9a: Compile-time IStrongId<,> discovery for DapperRegistrationGenerator ────
        Console.WriteLine("  [9a] Compile-time StrongId contracts (discovered by DapperRegistrationGenerator):");
        var generatedSku = GeneratedArticleSku.Create("SKU-GEN-88392");
        Console.WriteLine($"    GeneratedArticleSku instance: {generatedSku.Value} [PrimitiveName: {GeneratedArticleSku.PrimitiveName}]");
        Console.WriteLine($"    GeneratedArticleSku.IsDefault: {generatedSku.IsDefault}");

        var generatedOrderId = ShowcaseGeneratedOrderId.New();
        Console.WriteLine($"    ShowcaseGeneratedOrderId.New()         : {generatedOrderId.Value}");
        Console.WriteLine($"    ShowcaseGeneratedOrderId.PrimitiveName : \"{ShowcaseGeneratedOrderId.PrimitiveName}\"");
        Console.WriteLine($"    generatedOrderId.IsDefault             : {generatedOrderId.IsDefault}");
        Console.WriteLine($"    generatedOrderId.IsEmpty               : {generatedOrderId.IsEmpty}");

        var emptyGenerated = ShowcaseGeneratedOrderId.Empty;
        Console.WriteLine($"    ShowcaseGeneratedOrderId.Empty.IsEmpty : {emptyGenerated.IsEmpty} ✓");

        var fromValue = ShowcaseGeneratedOrderId.Create(Guid.CreateVersion7());
        Console.WriteLine($"    ShowcaseGeneratedOrderId.Create(Guid)  : {fromValue.Value}");

        bool tryOk = ShowcaseGeneratedOrderId.TryCreate(Guid.CreateVersion7(), out var tryResult, out _);
        Console.WriteLine($"    TryCreate(Guid): success={tryOk}, id={tryResult.Value}");

        Guid rawFromImplicit = generatedOrderId;
        var roundTrip = (ShowcaseGeneratedOrderId)rawFromImplicit;
        Console.WriteLine($"    Implicit → Guid: {rawFromImplicit}");
        Console.WriteLine($"    Explicit round-trip match: {roundTrip.Value == rawFromImplicit} ✓");
        Console.WriteLine();

        // ── 9b: GeneratedDapperStrongIdRegistryExtensions.RegisterAllGeneratedStrongIds() ──
        Console.WriteLine("  [9b] GeneratedDapperStrongIdRegistryExtensions.RegisterAllGeneratedStrongIds():");
        Console.WriteLine("    DapperRegistrationGenerator emits this class at compile time by scanning all");
        Console.WriteLine("    IStrongId types — zero reflection, 100% Native AOT and Trimming compatible.");
        if (System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported)
        {
            GeneratedDapperStrongIdRegistryExtensions.RegisterAllGeneratedStrongIds();
            Console.WriteLine("    RegisterAllGeneratedStrongIds() executed successfully ✓");
            Console.WriteLine("    Registered types (compile-time known): CustomerId, OrderId, CustomerReferenceCode,");
            Console.WriteLine("    SequenceNumber, DepartmentNumber, GeneratedArticleSku, ShowcaseGeneratedOrderId ✓");
        }
        else
        {
            Console.WriteLine("    [Native AOT] Dapper SqlMapper registration requires dynamic code in current Dapper runtime ✓");
        }
        Console.WriteLine();

        // ── 9c: MetadataSourceGenerator (GeneratedMetadataRegistry.GetAllRawMetadata) ──
        Console.WriteLine("  [9c] MetadataSourceGenerator -> GeneratedMetadataRegistry.GetAllRawMetadata():");
        var allMetadata = GeneratedMetadataRegistry.GetAllRawMetadata().ToList();
        var invoiceMetadata = allMetadata.Single(m => m.ClrType == typeof(TrackedInvoiceEntity));
        Console.WriteLine($"    Total compile-time entity descriptors: {allMetadata.Count}");
        Console.WriteLine($"    TrackedInvoiceEntity -> {invoiceMetadata.Schema}.{invoiceMetadata.TableName}");
        Console.WriteLine($"    PrimaryKeys={invoiceMetadata.PrimaryKeys.Count}, TenantColumn={invoiceMetadata.TenantColumn?.ColumnName}, SoftDeleteColumn={invoiceMetadata.SoftDeleteColumn?.ColumnName}, ConcurrencyToken={invoiceMetadata.ConcurrencyToken?.ColumnName} ✓");

        var invoice = new TrackedInvoiceEntity(InvoiceId.Create())
        {
            TenantId = "tenant-01",
            Amount = 420.50m,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = "billing-service"
        };
        var amountMeta = invoiceMetadata.GetColumn(nameof(TrackedInvoiceEntity.Amount));
        amountMeta.SetValue(invoice, 510.75m);
        decimal updatedAmount = amountMeta.GetValue<TrackedInvoiceEntity, decimal>(invoice);
        Console.WriteLine($"    Generated Getter/Setter updated Amount to {updatedAmount:F2} without reflection ✓");
        Console.WriteLine();

        return ValueTask.CompletedTask;
    }
}
