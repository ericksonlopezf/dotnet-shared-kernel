# Security Policy

## Supported Versions

| Version | Supported |
|---|---|
| 5.0.x | ✅ (candidate) |
| 4.0.x | ✅ (current stable) |
| 3.0.x | ⚠️ (security fixes only) |
| 2.0.x | ❌ |
| 1.1.x | ❌ |
| 1.0.x | ❌ |

## Reporting a Vulnerability

If you discover a security vulnerability, **please do not open a public issue.**

Instead, we encourage you to use [GitHub Private Vulnerability Reporting](https://docs.github.com/en/code-security/security-advisories/guidance-on-reporting-and-writing-information-about-vulnerabilities/privately-reporting-a-security-vulnerability) directly in this repository.

Alternatively, you can email **[ericksonlopezf@gmail.com](mailto:ericksonlopezf@gmail.com)** with:

1. **Description** of the vulnerability
2. **Steps to reproduce** (or a proof-of-concept)
3. **Impact assessment** — what an attacker could achieve
4. **Suggested fix** (optional)

### What to expect

- **Acknowledgement** within 48 hours.
- **Resolution target** within 14 days for critical issues, 30 days for others.
- **Coordinated Vulnerability Disclosure (CVD):** We ask for a reasonable embargo period before public disclosure to allow consumers to update.
- Credit in the release notes (unless you prefer to remain anonymous).

## Scope

This policy covers all 8 NuGet packages and source code under `src/` in `dotnet-shared-kernel`:
- `EricksonLopez.SharedKernel` (zero third-party runtime dependencies: references only .NET BCL and Tier-0 `EricksonLopez.Events.Contracts 3.0.0`)
- `EricksonLopez.SharedKernel.Persistence`
- `EricksonLopez.SharedKernel.SourceGenerators` (`netstandard2.0`, `PrivateAssets=all` Roslyn analyzer dependencies)
- `EricksonLopez.SharedKernel.Dapper` (integrates `Dapper` and `EricksonLopez.DomainPrimitives.Abstractions`)
- `EricksonLopez.SharedKernel.EntityFrameworkCore` (integrates `Microsoft.EntityFrameworkCore` and `EricksonLopez.DomainPrimitives.Abstractions`)
- `EricksonLopez.SharedKernel.Json` (integrates `System.Text.Json` and `EricksonLopez.DomainPrimitives.Abstractions`)
- `EricksonLopez.SharedKernel.OpenTelemetry` (integrates `OpenTelemetry.Api`)
- `EricksonLopez.SharedKernel.Testing`

## Supply Chain Security

This package suite implements multiple layers of supply chain security:

### Strong-Name Signing (Dual PublicSign / Full CI Signing)

Local and OSS PR builds currently use `<PublicSign>true</PublicSign>` with the tracked `EricksonLopez.snk` file (which transparently retains a legacy 596-byte key pair until owner rotation). During CI/release publishing (`.github/workflows/publish.yml`), the signing key is decoded from the ephemeral `${{ secrets.SNK_KEY }}` secret, built with `PublicSign=false` for full Strong-Name signing, and shredded immediately after publishing:

> **Owner Key-Rotation Action:** Planned key-hygiene hardening—replacing the tracked 596-byte `EricksonLopez.snk` with a 160-byte public-only key blob (`sn -p`), rotating `SNK_KEY` in CI secrets, and cleaning repository history—requires coordinated repository-owner key rotation.

```xml
<SignAssembly Condition="'$(STRYKER_MUTATION_RUN)' != 'true' and Exists('$(MSBuildThisFileDirectory)EricksonLopez.snk')">true</SignAssembly>
<PublicSign Condition="'$(SignAssembly)' == 'true' and '$(PublicSign)' == ''">true</PublicSign>
<AssemblyOriginatorKeyFile Condition="'$(SignAssembly)' == 'true' and Exists('$(MSBuildThisFileDirectory)EricksonLopez.snk')">$(MSBuildThisFileDirectory)EricksonLopez.snk</AssemblyOriginatorKeyFile>
```

### Sigstore Provenance Attestation

Every published NuGet package receives a [Sigstore](https://www.sigstore.dev/) provenance attestation via `actions/attest-build-provenance`. Consumers can verify package provenance locally using the GitHub CLI:

```bash
gh attestation verify EricksonLopez.SharedKernel.5.0.0.nupkg --owner ericksonlopezf
```

### NuGet Trusted Publishing (OIDC)

Package publishing uses NuGet Trusted Publishing via `NuGet/login`, which authenticates using GitHub Actions OIDC tokens — no static API keys are stored as secrets.

### Deterministic Builds

Builds are deterministic (`<Deterministic>true</Deterministic>`) and `ContinuousIntegrationBuild` is enabled in CI (`CI=true`), ensuring packages are reproducible.

### NuGet Audit

`NuGetAudit=true` is configured at the `all` level with `low` severity threshold, so dependency vulnerabilities are flagged at build time (`TreatWarningsAsErrors=true`).

### Dependabot

Dependabot is configured (`.github/dependabot.yml`) to check both `nuget` and `github-actions` dependencies weekly every Monday at `03:00`, automatically opening PRs for security updates.

## Security Boundaries & Known Risks

- **Identity & Boundary Guards:** `Entity<TId>(TId)` rejects `default(TId)` and `Entity<string>` rejects whitespace and `'\0'` null characters (`BC-019`). `DomainEvent` explicit constructors enforce UTC offsets (`Offset == TimeSpan.Zero`, `BC-018`).
- **No Sensitive Data in Domain Events by Default:** Consumers should avoid embedding unredacted PII, credentials, or secrets directly inside `DomainEvent` properties that are serialized to logs, OpenTelemetry tags, or integration transports.
- **Reflection-Gated Convenience APIs:** `DapperStrongIdRegistry.RegisterFromAssembly*`, `RegisterByConvention`, `ModelConfigurationBuilder.ConfigureStrongIdsFromAssembly*`, and `StrongIdJsonConverter*` carry `[RequiresDynamicCode]` / `[RequiresUnreferencedCode]`. In Native AOT / trimmed deployments, prefer explicit registration (`Register<,>()`, `ConfigureStrongId<,>()`) or `EricksonLopez.SharedKernel.SourceGenerators`.

