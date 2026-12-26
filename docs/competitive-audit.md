# Competitive Audit & Feature Comparison (`v5.0.0`)

---

## 1. Feature Matrix vs Ecosystem Alternatives

| Feature | `EricksonLopez.SharedKernel` (`v5.0.0`) | Ardalis.SharedKernel | CSharpFunctionalExtensions |
|---|:---:|:---:|:---:|
| **Zero-Reflection Compile-Time Metadata** | ✅ **Yes (`MetadataSourceGenerator` + `.Persistence`)** | ❌ No | ❌ No |
| **Native AOT & Trimming Discipline** | ✅ **`IsAotCompatible=true` / `IsTrimmable=true` (reflection APIs gated)** | ⚠️ Partial | ❌ No |
| **Roslyn Source Generators** | ✅ **Incremental Generators (`DapperRegistrationGenerator`, `MetadataSourceGenerator`)** | ❌ No | ❌ No |
| **Lazy Domain Event Backing** | ✅ **0 B on Read Paths** | ❌ List on ctor | ❌ N/A |
| **Stryker Mutation Policy** | ✅ **8 profiles (`high: 100`, `low: 98`, `break: 95`)** | ❌ Untested | ❌ Untested |
| **Code Coverage Policy** | ✅ **Coverlet + Codecov gate** | ⚠️ Standard | ⚠️ Standard |
