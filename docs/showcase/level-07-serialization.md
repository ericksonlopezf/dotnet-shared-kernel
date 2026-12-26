# Level 07 — Serialization & `System.Text.Json` Adapters (`v5.0.0`)

> **Executable Source:** [`samples/EricksonLopez.SharedKernel.Showcase/Levels/Level07_Serialization.cs`](../../samples/EricksonLopez.SharedKernel.Showcase/Levels/Level07_Serialization.cs)

---

## Scenarios Demonstrated

1. **Native AOT Compile-Time JSON Serialization (`SharedKernelShowcaseJsonContext`)**:
   - Uses `[JsonSerializable(typeof(OrderSummaryDto))]` and strongly-typed IDs (`OrderId`, `CustomerId`, `InvoiceId`, `CustomerReferenceCode`, `SequenceNumber`, `DepartmentNumber`) with zero runtime reflection.
2. **Direct Converter & Factory Usage (Non-AOT, `RuntimeFeature.IsDynamicCodeSupported`)**:
   - `StrongIdJsonConverter<CustomerId, Guid>` (`Read`, `Write`, `ReadAsPropertyName`, `WriteAsPropertyName`).
   - `StrongIdJsonConverterFactory` (`CanConvert`, bounded cached `CreateConverter`, and `Dictionary<CustomerId, string>` property-name serialization).
