## 📋 Description
<!-- Describe your changes in detail -->

## 🔗 Related Issues
<!-- Reference any related issue(s): Fixes #123 -->

## 🎯 Type of Change
- [ ] 🐛 Bug fix (non-breaking change fixing an issue)
- [ ] ✨ New feature (non-breaking change adding functionality)
- [ ] 💥 Breaking change (fix or feature causing existing functionality to change)
- [ ] ⚡ Performance improvement
- [ ] 📖 Documentation update
- [ ] 🧪 Tests enhancement
- [ ] 🔧 Maintenance / CI/CD

## 🛡️ Architectural & Quality Checklist
- [ ] Code strictly follows Clean Architecture, DDD, and Repository Invariants
- [ ] Single top-level type per `.cs` file in `src/` (`Count == 1`) with matching filename
- [ ] Explicit imports (`<ImplicitUsings>disable</ImplicitUsings>`) and `Nullable=enable` preserved
- [ ] Code is NativeAOT & Trimming compliant (`IsAotCompatible=true`, `EnableTrimAnalyzer=true`)
- [ ] Zero unnecessary heap allocations on hot execution paths
- [ ] All public APIs have XML documentation comments (`CS1591 = 0` under `TreatWarningsAsErrors=true`)
- [ ] Unit/adapter/AOT tests (`dotnet test -c Release`) and Showcase (`--all`) pass locally
- [ ] Repository compliance gate passes (`powershell -NoProfile -ExecutionPolicy Bypass -File scripts/verify-compliance.ps1`)
- [ ] Stryker mutation score verified ($\ge 95\%$ break threshold across `stryker*-config.json`)
- [ ] Adheres to Conventional Commits format (`feat:`, `fix:`, `docs:`, `perf:`, etc.)
- [ ] 100% of code, comments, documentation, and ASCII `Erickson Lopez` metadata are in English
