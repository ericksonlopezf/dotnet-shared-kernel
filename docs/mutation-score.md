# Mutation Score Policy & Stryker.NET Configuration (`v5.0.0`)

---

## 1. Stryker.NET Profile Matrix (8 Packages)

All 8 production packages in `src/` declare a dedicated Stryker.NET configuration enforcing identical quality thresholds (`high: 100`, `low: 98`, `break: 95`, `concurrency: 2`) and the anti-gaming exclusion policy (`scripts/verify-compliance.ps1` & `ADR-029`):

| Package | Config Profile | Thresholds (`high / low / break`) |
|---|---|---|
| `EricksonLopez.SharedKernel` | `stryker-config.json` | `100 / 98 / 95` |
| `EricksonLopez.SharedKernel.Persistence` | `stryker-persistence-config.json` | `100 / 98 / 95` |
| `EricksonLopez.SharedKernel.SourceGenerators` | `stryker-sourcegen-config.json` | `100 / 98 / 95` |
| `EricksonLopez.SharedKernel.Dapper` | `stryker-dapper-config.json` | `100 / 98 / 95` |
| `EricksonLopez.SharedKernel.EntityFrameworkCore` | `stryker-efcore-config.json` | `100 / 98 / 95` |
| `EricksonLopez.SharedKernel.Json` | `stryker-json-config.json` | `100 / 98 / 95` |
| `EricksonLopez.SharedKernel.OpenTelemetry` | `stryker-otel-config.json` | `100 / 98 / 95` |
| `EricksonLopez.SharedKernel.Testing` | `stryker-testing-config.json` | `100 / 98 / 95` |

---

## 2. Configured Thresholds vs. Empirical CI Evidence

- **Configured Policy Thresholds**: `high: 100`, `low: 98`, and `break: 95` represent the configured Stryker.NET reporting bands and release-blocking minimum (`>= 95%`), not a static pre-recorded 100% score claimed across every run.
- **Exclusion Scope**: Only `stryker-config.json` lists `ignore-methods: ["ConfigureAwait", "Dispose", "DisposeAsync"]` per [ADR-029](adr/adr-029-mutation-testing-bcl-redundancy-policy.md); all other 7 profiles specify zero method exclusions and `ignore-mutations: []`.
- **Empirical Enforcement**: Actual killed/survived/timeout mutant counts are computed dynamically per commit by `.github/workflows/mutation-testing.yml` (producing the `mutation-testing/stryker` commit status) and validated before NuGet publishing in `.github/workflows/publish.yml` via `scripts/verify-mutation-gate.js`.
