# Performance Guide — EricksonLopez.SharedKernel (`v5.0.0`)

Performance characteristics, memory allocation profiles, measured BenchmarkDotNet results, and Native AOT behavior for `EricksonLopez.SharedKernel`.

---

## 1. Performance Architecture

### 1.1. Lazy Allocation of Domain Events (`ADR-010`)

`AggregateRoot<TId>` keeps its internal `_domainEvents` backing list `null` until the first `RaiseDomainEvent` invocation and detaches it atomically via `Interlocked.Exchange` in `DrainDomainEvents()`:

```csharp
public IReadOnlyList<IDomainEvent> DrainDomainEvents()
{
    var local = Interlocked.Exchange(ref _domainEvents, null);
    if (local is null || local.Count == 0)
    {
        return ReadOnlyDomainEventList.Empty;
    }

    var snapshot = Interlocked.Exchange(ref _cachedSnapshot, null);
    return snapshot ?? new ReadOnlyDomainEventList(local.ToArray());
}
```

| Scenario | Heap Allocation (Events) | Computational Complexity |
|---|---|---|
| Hydrating aggregate from DB (no events raised) | **0 B** | O(1) |
| `DrainDomainEvents()` with no events | **0 B** (`ReadOnlyDomainEventList.Empty`) | O(1) |
| First `RaiseDomainEvent` | Backing `List<IDomainEvent>` allocation | O(1) |
| Subsequent `RaiseDomainEvent` calls | **0 B** amortized | O(1) amortized |
| `DrainDomainEvents()` when cached snapshot exists | **0 B** extra | O(1) atomic swap |

### 1.2. Entity Identity & Zero-Boxing Hash Codes

```csharp
public override int GetHashCode()
    => HashCode.Combine(GetType(), Id);
```

For value-type `TId` (`Guid`, `long`, `int`, `readonly record struct`), `HashCode.Combine` uses generic specialization without boxing, and `Entity<TId>.Equals` compares `GetType() == other.GetType()` and `EqualityComparer<TId>.Default.Equals(Id, other.Id)` with `0 B` heap allocation.

### 1.3. Native AOT & Trimming Characteristics

Runtime assemblies enforce `<IsAotCompatible>true</IsAotCompatible>` and `<IsTrimmable>true</IsTrimmable>` on `.NET 10 LTS` (`net10.0`, `TreatWarningsAsErrors=true`):

- **Zero Dynamic Reflection on Core & Explicit Adapter Paths:** `EricksonLopez.SharedKernel`, `.Persistence`, `.OpenTelemetry`, `.Testing`, `DapperStrongIdRegistry.Register<,>()`, `EntityIdTypeHandler<TId>`, `DapperBclTypeHandlerRegistry.RegisterAll()`, `ConfigureStrongId<,>()`, and `SharedKernelJsonModifiers`.
- **Compile-Time Roslyn Generation:** `DapperRegistrationGenerator` and `MetadataSourceGenerator` (`netstandard2.0`) eliminate runtime reflection scanning.
- **Explicitly Annotated Reflection Convenience APIs:** `RegisterFromAssembly*`, `RegisterByConvention`, `ConfigureStrongIdsFromAssembly*`, and `StrongIdJsonConverter*` are marked `[RequiresDynamicCode]` / `[RequiresUnreferencedCode]`.

---

## 2. Measured BenchmarkDotNet Results

All measurements below are taken verbatim from BenchmarkDotNet `v0.15.8` runs recorded on `Windows 11`, `AMD Ryzen 7 9800X3D 4.70GHz` (8 physical / 8 logical cores), `X64 RyuJIT x86-64-v4`, `.NET 10.0`:

### 2.1. Core Operations (`SharedKernelBenchmarks`, `.NET 10.0.14`, `ShortRun`)

| Method | Mean | Error | StdDev | Gen0 | Allocated |
|---|---:|---:|---:|:---:|---:|
| `EntityEquality_SameId` | 0.4191 ns | 0.3230 ns | 0.0177 ns | - | **0 B** |
| `EntityEquality_DifferentId` | 0.4404 ns | 0.3043 ns | 0.0167 ns | - | **0 B** |
| `EntityGetHashCode` | 4.2015 ns | 1.7085 ns | 0.0936 ns | - | **0 B** |
| `AggregateDrainDomainEvents_NoEvents` | 4.3552 ns | 0.7671 ns | 0.0420 ns | - | **0 B** |
| `AggregateRaiseDomainEvent_FirstTime` *(incl. `new BenchmarkAggregate`)* | 12.1541 ns | 2.8647 ns | 0.1570 ns | 0.0027 | 136 B |
| `AggregateRaiseDomainEvent_Subsequent` *(incl. `new BenchmarkAggregate`)* | 18.0480 ns | 5.7717 ns | 0.3164 ns | 0.0027 | 136 B |
| `AggregateDrainDomainEvents_WithEvents` *(incl. `new BenchmarkAggregate`)* | 25.8235 ns | 3.4662 ns | 0.1900 ns | 0.0038 | 192 B |

### 2.2. Competitive Hydration & Drain Parity (`AggregateHydrationBenchmarks`, `.NET 10.0.10`, `ShortRun`)

Measured against a simulated eager-list baseline (`ArdalisSimulatedAggregateRoot` allocating `new List<ArdalisSimulatedDomainEvent>()` in its constructor) from `BenchmarkDotNet.Artifacts/results/`:

| Method | Mean | Error | StdDev | Ratio | Gen0 | Allocated | Alloc Ratio |
|---|---:|---:|---:|---:|---:|---:|---:|
| `Ardalis_AggregateHydration_ZeroEvents` *(baseline)* | 5.329 ns | 2.837 ns | 0.1555 ns | 1.00 | 0.0014 | 72 B | 1.00 |
| `EricksonLopez_AggregateHydration_ZeroEvents` | **2.055 ns** | 1.121 ns | 0.0614 ns | **0.39** | 0.0008 | **40 B** *(0 B event buffer)* | **0.56** |
| `Ardalis_DrainEvents_WithEvents` | 37.541 ns | 4.432 ns | 0.2429 ns | 7.05 | 0.0039 | 200 B | 2.78 |
| `EricksonLopez_DrainEvents_WithEvents` | **11.376 ns** | 6.177 ns | 0.3386 ns | **2.14** | 0.0022 | **112 B** | **1.56** |

> [!NOTE]
> The `40 B` allocation in `EricksonLopez_AggregateHydration_ZeroEvents` is the CLR reference object shell of `BenchmarkAggregate` itself (compared to `72 B` when eagerly allocating `List<DomainEvent>`). The domain event buffer remains `null` (`0 B`).

---

## 3. Running BenchmarkDotNet Locally

Run the BenchmarkDotNet suite locally against [`benchmarks/results/baseline.json`](../benchmarks/results/baseline.json):

```bash
dotnet run --project benchmarks/EricksonLopez.SharedKernel.Benchmarks/EricksonLopez.SharedKernel.Benchmarks.csproj -c Release --framework net10.0 -- --filter "*" --job short --exporters json --memory
```

See [`.github/workflows/benchmark-allocations-check.yml`](../.github/workflows/benchmark-allocations-check.yml), [`.github/workflows/benchmark-regression-gate.yml`](../.github/workflows/benchmark-regression-gate.yml), and [`scripts/verify-benchmark-gate.ps1`](../scripts/verify-benchmark-gate.ps1) for automated PR zero-allocation and regression verification.
