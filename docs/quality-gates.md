# DevSecOps Quality Gates Specification (`v5.0.0`)

---

## 1. Mandatory Quality Gates

1. **Gate 1: Build & Diagnostics** (`TreatWarningsAsErrors=true`, `WarningLevel=5`, `AnalysisLevel=10.0-recommended`, `CS1591` XML docs)
2. **Gate 2: Pure `.NET 10 LTS` Test Suite** (12 test projects on `net10.0`)
3. **Gate 3: Code Coverage** (Coverlet `coverlet.runsettings` + Codecov)
4. **Gate 4: Repository Governance** (`scripts/verify-compliance.ps1` — 14 checks including `kebab-case.md`, zero `[Obsolete]` in `src/`, MIT headers, single top-level type, SourceLink, README parity, Stryker parity)
5. **Gate 5: Native AOT Smoke Test** (`PublishAot=true` binaries for `AotSmokeTest` and `Showcase --all` via `aot-smoke-test.yml`)
6. **Gate 6: Stryker Mutation Testing** (`high: 100`, `low: 98`, `break: 95` across all 8 `stryker*-config.json` profiles, enforced by `scripts/verify-mutation-gate.js`)
7. **Gate 7: Benchmark Zero-Allocation & Regression Gates** (`benchmark-allocations-check.yml` and `scripts/verify-benchmark-gate.ps1`)
