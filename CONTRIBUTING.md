# Contributing to EricksonLopez.SharedKernel

Thank you for your interest in contributing! This document provides guidelines for contributing to this project.

## Getting Started

1. **Fork** the repository
2. **Clone** your fork locally
3. Create a **branch**: `git checkout -b feature/your-feature develop`
4. Make your changes
5. **Run tests** to ensure nothing is broken
6. **Commit** with a conventional commit message
7. **Push** to your fork and create a **Pull Request** against `develop`

## Prerequisites

Before contributing, ensure you have the following installed:
- **[.NET 10.0 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)** — version `10.0.100` or compatible (see [`global.json`](global.json))
- An IDE such as Visual Studio, JetBrains Rider, or VS Code with the C# Dev Kit

## Development Setup

```bash
# Clone
git clone https://github.com/<your-username>/dotnet-shared-kernel.git
cd dotnet-shared-kernel

# Restore dependencies
dotnet restore

# Build (Release configuration)
dotnet build --configuration Release

# Run all tests
dotnet test --configuration Release

# Run with code coverage
dotnet test --configuration Release --collect:"XPlat Code Coverage"
```

> [!NOTE]
> There are no custom build scripts (`build.ps1` / `build.sh`). Use the standard `dotnet` CLI commands above.

## Code Standards

This project enforces strict code quality and repository invariants. Your PR must pass all of these:

- **TreatWarningsAsErrors** — zero warnings allowed (`CS1591` XML documentation enforced on all public APIs)
- **Explicit Imports Mandatory** — `<ImplicitUsings>disable</ImplicitUsings>` across all projects
- **Single Top-Level Type Per File (`Count == 1`)** — every `.cs` file under `src/` declares exactly one top-level type matching its filename
- **Nullable enabled** — `<Nullable>enable</Nullable>` across all assemblies
- **WarningLevel 5 & AnalysisLevel `10.0-recommended`** — maximum analyzer sensitivity
- **EnforceCodeStyleInBuild & EditorConfig** — formatting rules in `.editorconfig` (`tests/.editorconfig` scopes `IDE1006` suppression for Roy Osherove `Method_Scenario_Result` test names per [ADR-030](docs/adr/adr-030-method-scenario-result-test-naming.md))
- **100% English & ASCII Identity** — all code, comments, and documentation in English; author/copyright strictly ASCII `Erickson Lopez`
- **Repository Compliance Gate** — `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/verify-compliance.ps1` must pass with `0` violations

### Branching Strategy

CI runs on `main` and `develop` branches. Use the following prefixes:
- `feature/*` — For new abstractions or features.
- `fix/*` — For bug fixes.
- `docs/*` — For documentation updates.
- `chore/*` — For tooling, CI/CD, or dependency updates.

Pull Requests should target the `develop` branch.

### Commit Conventions

We strictly follow [Conventional Commits](https://www.conventionalcommits.org/). Your commit messages should be structured as follows:

```
<type>[optional scope]: <description>
```

**Allowed types:** `feat`, `fix`, `docs`, `style`, `refactor`, `perf`, `test`, `build`, `ci`, `chore`.

## Test Structure

This repository maintains 12 test projects under `tests/` plus the executable `samples/EricksonLopez.SharedKernel.Showcase` and `benchmarks/EricksonLopez.SharedKernel.Benchmarks`:

1. **`EricksonLopez.SharedKernel.UnitTests`** — Unit, concurrency, and adversarial tests for core domain primitives (`Entity<TId>`, `AggregateRoot<TId>`, `DomainEvent`, `IEntityId<TSelf>`, `OperationTimeContext`) and `.Persistence`.
2. **`EricksonLopez.SharedKernel.ArchitectureTests`** — Zero-dependency architecture enforcement tests using BCL reflection/metadata to verify boundary constraints (zero third-party runtime dependencies in core, zero sibling leaks, sealed concrete types).
3. **`EricksonLopez.SharedKernel.IntegrationTests`** — End-to-end integration and Native AOT publish/execution verification.
4. **`EricksonLopez.SharedKernel.AotSmokeTest`** — Dedicated `PublishAot=true` Native AOT smoke-test executable.
5. **Adapter & Tooling Test Suites** — `Dapper.Tests`, `EntityFrameworkCore.Tests`, `Json.Tests`, `OpenTelemetry.Tests`, `SourceGenerators.Tests`, `Testing.Tests`, plus `ConsumerDomains` and `TestingUtilities`.
6. **`EricksonLopez.SharedKernel.Benchmarks`** — Performance benchmarks using `BenchmarkDotNet` (`Release` mode).

```bash
# Run full solution test suite
dotnet test EricksonLopez.SharedKernel.slnx --configuration Release

# Run unit tests only
dotnet test tests/EricksonLopez.SharedKernel.UnitTests/EricksonLopez.SharedKernel.UnitTests.csproj --configuration Release

# Run architecture tests only
dotnet test tests/EricksonLopez.SharedKernel.ArchitectureTests/EricksonLopez.SharedKernel.ArchitectureTests.csproj --configuration Release

# Run the 12-level executable Showcase
dotnet run --project samples/EricksonLopez.SharedKernel.Showcase/EricksonLopez.SharedKernel.Showcase.csproj --configuration Release -- --all

# Run benchmarks
dotnet run --project benchmarks/EricksonLopez.SharedKernel.Benchmarks/EricksonLopez.SharedKernel.Benchmarks.csproj --configuration Release --framework net10.0
```

## Mutation Testing (Stryker)

The CI pipeline runs Stryker.NET mutation testing across all 8 `stryker*-config.json` profiles with identical thresholds (`high: 100`, `low: 98`, `break: 95`, `concurrency: 2`):

| Threshold | Value |
|---|---|
| Break (CI failure) | 95% |
| Low (warning) | 98% |
| High (target) | 100% |

To run Stryker locally:

```bash
dotnet tool restore
dotnet stryker --config-file stryker-config.json
```

## NativeAOT Verification

Before merging any PR that touches the `src/` directory, CI verifies that the smoke-test and showcase binaries compile without AOT/trimming warnings (`IL2026` / `IL3050`):

```bash
dotnet publish tests/EricksonLopez.SharedKernel.AotSmokeTest/EricksonLopez.SharedKernel.AotSmokeTest.csproj -c Release -r linux-x64 -p:TreatWarningsAsErrors=true
dotnet publish samples/EricksonLopez.SharedKernel.Showcase/EricksonLopez.SharedKernel.Showcase.csproj -c Release -r linux-x64 -p:TreatWarningsAsErrors=true
```

Any `IL3050` or `IL2026` warnings will fail the build. Ensure AOT-safe paths do not introduce reflection or dynamic code without explicit `[RequiresDynamicCode]` / `[RequiresUnreferencedCode]` guards.

## Pull Request Guidelines

- **One concern per PR** — keep changes focused and complete the checklist in [`.github/PULL_REQUEST_TEMPLATE.md`](.github/PULL_REQUEST_TEMPLATE.md)
- **Include tests** — all new code must have unit tests following `Method_Scenario_Result` naming
- **Update CHANGELOG.md** — add verifiable changes under `[Unreleased]`
- **Follow SemVer** — breaking changes require a major version bump discussion
- **No `bin/` or `obj/`** — ensure build artifacts are not committed
- **Adhere to Code of Conduct** — follow [`CODE_OF_CONDUCT.md`](CODE_OF_CONDUCT.md)

## What to Contribute

- 🐛 Bug fixes with a failing test that proves the fix
- 📖 Documentation improvements
- ⚡ Performance improvements (with benchmark evidence)
- ✨ New abstractions (open an issue first to discuss the design)

## What NOT to Contribute

- ❌ External runtime dependencies — this package has zero third-party runtime dependencies by design ([ADR-002](docs/adr/adr-002-zero-functional-dependencies.md), [ADR-014](docs/adr/adr-014-removal-of-result-dependency.md), [ADR-035](docs/adr/adr-035-events-contracts-tier-0-foundation-boundary.md))
- ❌ Custom `DomainException` or classes inheriting from `System.Exception` for domain logic control flow — PRs introducing business exceptions will be rejected per [ADR-028](docs/adr/adr-028-result-first-architecture-over-domain-exceptions.md). Domain and application validation errors must be represented via `Result<T>` and `Error` records in consumer tiers.
- ❌ Generic repository markers (`IRepository<TEntity, TId>`) or Unit of Work abstractions in Tier 0 — rejected per [ADR-018](docs/adr/adr-018-rejection-of-generic-repository.md) and [ADR-019](docs/adr/adr-019-rejection-of-unit-of-work.md).
- ❌ Breaking API changes without prior discussion
- ❌ Generated files or build artifacts
- ❌ Reflection-based code that breaks NativeAOT/Trimming compatibility ([ADR-007](docs/adr/adr-007-native-aot-compatibility.md))

## License

By contributing, you agree that your contributions will be licensed under the [MIT License](LICENSE).
