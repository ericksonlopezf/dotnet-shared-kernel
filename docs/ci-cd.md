# CI/CD Pipeline & Automation — EricksonLopez.SharedKernel (`v5.0.0`)

Comprehensive technical documentation for all build, test, quality, benchmark, compliance, and release automation pipelines in `EricksonLopez.SharedKernel`.

---

## 1. Workflows Architecture Overview

The repository utilizes **11 GitHub Actions workflows** and **1 Dependabot configuration**:

```mermaid
flowchart TD
    subgraph CI ["Continuous Integration (Pull Request and Push to main or develop)"]
        CI_ORCH["ci.yml (Orchestrator)"]
        BUILD_TEST["dotnet-build-test.yml (Build, Test, Coverlet, Sonar)"]
        AOT_GATE["aot-smoke-test.yml (Native AOT Publish and Execute)"]
        COMP_GATE["repo-compliance.yml (verify-compliance.ps1)"]

        CI_ORCH --> BUILD_TEST
        CI_ORCH --> AOT_GATE
    end

    subgraph CD ["Continuous Delivery and Release Please (Push to main and Tag)"]
        RP["release-please.yml (Conventional Commits and SemVer Tagging)"]
        PUB["publish.yml (Verify Mutation Gate, Pack 8 Packages, Attest and NuGet OIDC)"]

        RP -- "On Release PR Merge" --> PUB
    end

    subgraph PR_GATES ["Pull Request Benchmark Gates"]
        ALLOC["benchmark-allocations-check.yml (Zero-Allocation Hot-Path Gate)"]
        REG["benchmark-regression-gate.yml (verify-benchmark-gate.ps1)"]
    end

    subgraph SCHED ["Scheduled Performance and Mutation Baselines"]
        MUT["mutation-testing.yml (8-Package Stryker.NET Matrix 100/98/95)"]
        BENCH["weekly-benchmarks.yml (Weekly BenchmarkDotNet Run)"]
        BENCH_BASE["benchmarks.yml (Tag and On-Demand Baseline Capture)"]
    end
```

---

## 2. Workflows Catalog (11 Workflows)

| Workflow File | Purpose | Trigger |
|---|---|---|
| `.github/workflows/ci.yml` | CI Orchestrator invoking `dotnet-build-test.yml` and `aot-smoke-test.yml` | Push / PR to `main`, `develop` |
| `.github/workflows/dotnet-build-test.yml` | Multi-TFM `Release` build, 12-project test run, Coverlet coverage, SonarCloud | `workflow_call` |
| `.github/workflows/aot-smoke-test.yml` | Native AOT publish & execution for `EricksonLopez.SharedKernel.AotSmokeTest` and `EricksonLopez.SharedKernel.Showcase --all` | Push / PR to `main`, `develop`, `workflow_call`, `workflow_dispatch` |
| `.github/workflows/repo-compliance.yml` | Executes `scripts/verify-compliance.ps1` across all 14 governance & parity gates | Push / PR to `main`, `develop`, `workflow_dispatch` |
| `.github/workflows/benchmark-allocations-check.yml` | Asserts `0 B` allocation on `EricksonLopez.*` hot-path benchmarks | PR to `main`, `workflow_dispatch` |
| `.github/workflows/benchmark-regression-gate.yml` | Executes BenchmarkDotNet `--exporters json` + `scripts/verify-benchmark-gate.ps1` | Push / PR to `main`, `workflow_dispatch` |
| `.github/workflows/mutation-testing.yml` | Runs Stryker.NET (`high: 100`, `low: 98`, `break: 95`) across all 8 `stryker*-config.json` profiles and sets commit status | Push to `main`, Weekly Monday, `workflow_dispatch` |
| `.github/workflows/publish.yml` | Runs `scripts/verify-mutation-gate.js`, packs all 8 `src/` `.nupkg` packages, generates Sigstore provenance attestations, and publishes to NuGet via OIDC | Push of `v*.*.*` tag, `workflow_dispatch` |
| `.github/workflows/release-please.yml` | Conventional Commits release automation (`Directory.Build.props`, `CHANGELOG.md`, `.release-please-manifest.json`) | Push to `main` |
| `.github/workflows/benchmarks.yml` | Baseline benchmark execution | Tag push `v*`, `workflow_dispatch` |
| `.github/workflows/weekly-benchmarks.yml` | Scheduled weekly BenchmarkDotNet run | Weekly Sunday, `workflow_dispatch` |

---

## 3. Supply Chain Security, Secrets & Local Execution

### Referenced Workflow Secrets
Only the following secrets are referenced across `.github/workflows/*.yml`:
- `SNK_KEY`: Base64-encoded Strong-Name key (`.snk`) decoded in CI/publish workflows (`PublicSign=false` in `aot-smoke-test.yml`, `dotnet-build-test.yml`, `publish.yml`).
- `CODECOV_TOKEN`: Codecov upload token (`dotnet-build-test.yml`, `publish.yml`).
- `SONAR_TOKEN`: SonarCloud analysis token (`dotnet-build-test.yml`).
- `GITHUB_TOKEN`: Built-in GitHub Actions token for Sonar PR/branch context and Stryker commit status reporting (`dotnet-build-test.yml`, `mutation-testing.yml`).

### Supply Chain Security & Dependabot
- **Strong-Name Signing:** Local/OSS builds use `<PublicSign>true</PublicSign>` with the public key blob in `EricksonLopez.snk`; CI/release builds inject `SNK_KEY` and set `PublicSign=false` for full RSA Strong-Name signing.
- **SourceLink & Symbols:** Centralized `Microsoft.SourceLink.GitHub` (`Deterministic=true`, `PublishRepositoryUrl=true`, `.snupkg` symbol packages).
- **NuGet Audit:** `NuGetAudit=true`, `NuGetAuditMode=all`, `NuGetAuditLevel=low`.
- **Trusted Publishing & Provenance:** NuGet OIDC (`NuGet/login`) and Sigstore build provenance attestations (`actions/attest-build-provenance`, verifiable via `gh attestation verify`).
- **Dependabot (`.github/dependabot.yml`):** Weekly dependency updates every Monday at `03:00` for `nuget` (grouped by `Microsoft.Extensions.*`, `Microsoft.EntityFrameworkCore*`, `Dapper*`, and test dependencies) and `github-actions`.

### Running Pipelines Locally

```bash
# 1. Build & Test (all TFMs, Release)
dotnet build EricksonLopez.SharedKernel.slnx -c Release
dotnet test EricksonLopez.SharedKernel.slnx -c Release --no-build

# 2. Native AOT Smoke Test
dotnet publish tests/EricksonLopez.SharedKernel.AotSmokeTest/EricksonLopez.SharedKernel.AotSmokeTest.csproj -c Release -r win-x64 -p:TreatWarningsAsErrors=true
dotnet publish samples/EricksonLopez.SharedKernel.Showcase/EricksonLopez.SharedKernel.Showcase.csproj -c Release -r win-x64 -p:TreatWarningsAsErrors=true

# 3. Repository Compliance Gate
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/verify-compliance.ps1

# 4. Stryker Mutation Testing (per profile)
dotnet stryker --config-file stryker-config.json
```
