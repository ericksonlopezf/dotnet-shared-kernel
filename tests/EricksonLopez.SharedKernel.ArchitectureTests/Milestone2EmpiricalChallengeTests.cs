// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Text.RegularExpressions;
using AwesomeAssertions;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.ConsumerDomains.Accounting;
using EricksonLopez.SharedKernel.ConsumerDomains.Identity;
using EricksonLopez.SharedKernel.ConsumerDomains.Inventory;
using EricksonLopez.SharedKernel.ConsumerDomains.Purchases;
using EricksonLopez.SharedKernel.ConsumerDomains.Sales;
using EricksonLopez.SharedKernel.Dapper;
using EricksonLopez.SharedKernel.EntityFrameworkCore;
using EricksonLopez.SharedKernel.Json;
using EricksonLopez.SharedKernel.OpenTelemetry;
using EricksonLopez.SharedKernel.Persistence;
using Xunit;
using Xunit.Abstractions;

namespace EricksonLopez.SharedKernel.ArchitectureTests;

/// <summary>
/// Empirical Challenger suite for Milestone 2:
/// 1. Cross-Context Coupling & Type Leakage Challenge
/// 2. Abstraction Justification Exhaustive Coverage & Consistency Challenge
/// 3. Dependency Direction Strict Invariant Challenge
/// </summary>
public sealed class Milestone2EmpiricalChallengeTests
{
    private readonly ITestOutputHelper _output;

    private static readonly string[] ConsumerDomainNames =
    [
        "Sales",
        "Purchases",
        "Inventory",
        "Accounting",
        "Identity"
    ];

    public Milestone2EmpiricalChallengeTests(ITestOutputHelper output)
    {
        _output = output;
    }

    private static string FindRepoRoot()
    {
        var dir = AppContext.BaseDirectory;
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir, "EricksonLopez.SharedKernel.slnx")) ||
                File.Exists(Path.Combine(dir, "Directory.Build.props")))
            {
                return dir;
            }
            var parent = Directory.GetParent(dir);
            dir = parent?.FullName;
        }
        throw new InvalidOperationException("Could not find repository root containing EricksonLopez.SharedKernel.slnx");
    }

    // VECTOR 1: Cross-Context Coupling & Type Leakage Challenge

    [Fact]
    public void Challenge1A_ConsumerDomains_ReflectiveDeepScan_MustHaveZeroLateralReferences()
    {
        var consumerAssembly = typeof(Order).Assembly;
        var violations = new List<string>();

        foreach (var domain in ConsumerDomainNames)
        {
            var targetNs = $"EricksonLopez.SharedKernel.ConsumerDomains.{domain}";
            var otherDomainNss = ConsumerDomainNames
                .Where(d => d != domain)
                .Select(d => $"EricksonLopez.SharedKernel.ConsumerDomains.{d}")
                .ToArray();

            var domainTypes = consumerAssembly.GetTypes()
                .Where(t => t.Namespace == targetNs)
                .ToList();

            domainTypes.Should().NotBeEmpty(because: $"Domain '{domain}' must contain defined types.");

            foreach (var type in domainTypes)
            {
                // Check base class
                var baseType = type.BaseType;
                while (baseType != null && baseType != typeof(object))
                {
                    CheckTypeReference(type, "BaseType", baseType, otherDomainNss, violations);
                    baseType = baseType.BaseType;
                }

                // Check implemented interfaces
                foreach (var iface in type.GetInterfaces())
                {
                    CheckTypeReference(type, "Interface", iface, otherDomainNss, violations);
                }

                // Check fields
                foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static))
                {
                    CheckTypeReference(type, $"Field '{field.Name}'", field.FieldType, otherDomainNss, violations);
                }

                // Check properties
                foreach (var prop in type.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static))
                {
                    CheckTypeReference(type, $"Property '{prop.Name}'", prop.PropertyType, otherDomainNss, violations);
                }

                // Check methods & constructors
                foreach (var ctor in type.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
                {
                    foreach (var param in ctor.GetParameters())
                    {
                        CheckTypeReference(type, $"Ctor param '{param.Name}'", param.ParameterType, otherDomainNss, violations);
                    }
                }

                foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                {
                    CheckTypeReference(type, $"Method '{method.Name}' return", method.ReturnType, otherDomainNss, violations);
                    foreach (var param in method.GetParameters())
                    {
                        CheckTypeReference(type, $"Method '{method.Name}' param '{param.Name}'", param.ParameterType, otherDomainNss, violations);
                    }
                }
            }
        }

        foreach (var v in violations)
        {
            _output.WriteLine($"VIOLATION: {v}");
        }

        violations.Should().BeEmpty(
            because: "Deep reflection across all 5 consumer domains must reveal ZERO lateral dependencies or type references.");
    }

    [Fact]
    public void Challenge1B_DomainEvents_MustNotLeakDomainSpecificTypesToOtherContexts()
    {
        var consumerAssembly = typeof(Order).Assembly;
        var eventTypes = consumerAssembly.GetTypes()
            .Where(t => typeof(DomainEvent).IsAssignableFrom(t) && !t.IsAbstract)
            .ToList();

        eventTypes.Should().NotBeEmpty(because: "Consumer domains must declare concrete domain events.");

        foreach (var evt in eventTypes)
        {
            var eventNs = evt.Namespace ?? string.Empty;
            if (eventNs.Contains(".Tests."))
            {
                continue; // Skip synthetic test events
            }

            var currentDomain = ConsumerDomainNames.FirstOrDefault(d => eventNs.EndsWith(d, StringComparison.Ordinal));
            if (currentDomain is null)
            {
                continue;
            }
            var otherDomainNss = ConsumerDomainNames
                .Where(d => d != currentDomain)
                .Select(d => $"EricksonLopez.SharedKernel.ConsumerDomains.{d}")
                .ToArray();

            foreach (var prop in evt.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                var propType = prop.PropertyType;
                foreach (var otherNs in otherDomainNss)
                {
                    var propTypeFullName = propType.FullName ?? propType.Name;
                    propTypeFullName.Should().NotContain(otherNs,
                        because: $"Domain event '{evt.Name}' in domain '{currentDomain}' must not leak type '{propTypeFullName}' from sibling context '{otherNs}'.");
                }
            }
        }
    }

    [Fact]
    public void Challenge1C_ConsumerDomains_MustNotReferenceAdaptersOrInfrastructure()
    {
        var consumerAssembly = typeof(Order).Assembly;

        var violations = ArchitectureReflectionVerifier.FindForbiddenDependencies(
            consumerAssembly,
            static t =>
            {
                var ns = ArchitectureReflectionVerifier.GetEffectiveNamespace(t);
                return ns.StartsWith("EricksonLopez.SharedKernel.ConsumerDomains", StringComparison.Ordinal) &&
                       !ns.StartsWith("EricksonLopez.SharedKernel.ConsumerDomains.Tests", StringComparison.Ordinal);
            },
            "Microsoft.EntityFrameworkCore",
            "Dapper",
            "Microsoft.AspNetCore",
            "EricksonLopez.SharedKernel.EntityFrameworkCore",
            "EricksonLopez.SharedKernel.Dapper",
            "EricksonLopez.SharedKernel.Json",
            "EricksonLopez.SharedKernel.OpenTelemetry");

        violations.Should().BeEmpty(
            because: $"Consumer domain implementations must never depend on infrastructure or adapters: {string.Join(", ", violations)}");
    }

    private static void CheckTypeReference(Type hostType, string memberDesc, Type refType, string[] prohibitedNamespaces, List<string> violations)
    {
        var typesToCheck = new List<Type> { refType };
        if (refType.IsGenericType)
        {
            typesToCheck.AddRange(refType.GetGenericArguments());
        }

        foreach (var t in typesToCheck)
        {
            var fullName = t.FullName ?? t.Name;
            foreach (var prohibited in prohibitedNamespaces)
            {
                if (fullName.StartsWith(prohibited, StringComparison.OrdinalIgnoreCase))
                {
                    violations.Add($"{hostType.FullName} ({memberDesc}) references prohibited sibling type '{fullName}'");
                }
            }
        }
    }

    // VECTOR 2: Live Public API Surface, Sealing, Namespaces & Field Hygiene

    private static (string PackageName, Assembly Assembly)[] GetRuntimeProductionAssemblies() =>
    [
        ("EricksonLopez.SharedKernel", typeof(Entity<>).Assembly),
        ("EricksonLopez.SharedKernel.Persistence", typeof(TableAttribute).Assembly),
        ("EricksonLopez.SharedKernel.Dapper", typeof(StrongIdTypeHandler<,>).Assembly),
        ("EricksonLopez.SharedKernel.EntityFrameworkCore", typeof(DomainEventsInterceptor).Assembly),
        ("EricksonLopez.SharedKernel.Json", typeof(SharedKernelJsonModifiers).Assembly),
        ("EricksonLopez.SharedKernel.OpenTelemetry", typeof(SharedKernelInstrumentation).Assembly),
        ("EricksonLopez.SharedKernel.Testing", typeof(EricksonLopez.SharedKernel.Testing.DomainEventCollector).Assembly)
    ];

    private static string ResolveSourceGeneratorsAssemblyPath(string repoRoot)
    {
#if DEBUG
        var preferredConfig = "Debug";
        var fallbackConfig = "Release";
#else
        var preferredConfig = "Release";
        var fallbackConfig = "Debug";
#endif
        var preferredPath = Path.Combine(repoRoot, "src", "EricksonLopez.SharedKernel.SourceGenerators", "bin", preferredConfig, "netstandard2.0", "EricksonLopez.SharedKernel.SourceGenerators.dll");
        if (File.Exists(preferredPath))
        {
            return preferredPath;
        }

        var fallbackPath = Path.Combine(repoRoot, "src", "EricksonLopez.SharedKernel.SourceGenerators", "bin", fallbackConfig, "netstandard2.0", "EricksonLopez.SharedKernel.SourceGenerators.dll");
        if (File.Exists(fallbackPath))
        {
            return fallbackPath;
        }

        throw new FileNotFoundException($"Could not locate compiled SourceGenerators assembly at '{preferredPath}' or '{fallbackPath}'.");
    }

    private static IReadOnlyList<(string Package, string Namespace, string TypeName)> DiscoverExportedPublicTypes()
    {
        var repoRoot = FindRepoRoot();
        var discovered = new List<(string Package, string Namespace, string TypeName)>();

        foreach (var (pkgName, asm) in GetRuntimeProductionAssemblies())
        {
            foreach (var type in asm.GetExportedTypes().Where(static t => t.IsPublic && !t.IsNested))
            {
                discovered.Add((pkgName, type.Namespace ?? string.Empty, type.Name));
            }
        }

        var sourceGenDll = ResolveSourceGeneratorsAssemblyPath(repoRoot);
        using var peStream = File.OpenRead(sourceGenDll);
        using var peReader = new System.Reflection.PortableExecutable.PEReader(peStream);
        var metaReader = peReader.GetMetadataReader();
        foreach (var handle in metaReader.TypeDefinitions)
        {
            var td = metaReader.GetTypeDefinition(handle);
            var visibility = td.Attributes & TypeAttributes.VisibilityMask;
            if (visibility == TypeAttributes.Public)
            {
                var name = metaReader.GetString(td.Name);
                var ns = metaReader.GetString(td.Namespace);
                if (name != "<Module>")
                {
                    discovered.Add(("EricksonLopez.SharedKernel.SourceGenerators", ns, name));
                }
            }
        }

        return discovered;
    }

    [Fact]
    public void PublicApiSurface_AcrossAllProductionAssemblies_MatchesExpectedManifest()
    {
        var expectedPublicTypes = new HashSet<(string Package, string TypeName)>
        {
            // EricksonLopez.SharedKernel (15)
            ("EricksonLopez.SharedKernel", "AggregateRoot`1"),
            ("EricksonLopez.SharedKernel", "AuditableAggregateRoot`1"),
            ("EricksonLopez.SharedKernel", "AuditableEntity`1"),
            ("EricksonLopez.SharedKernel", "DomainEvent"),
            ("EricksonLopez.SharedKernel", "DomainEventIdentityEqualityComparer"),
            ("EricksonLopez.SharedKernel", "Entity`1"),
            ("EricksonLopez.SharedKernel", "IAggregateRoot"),
            ("EricksonLopez.SharedKernel", "IAuditableEntity"),
            ("EricksonLopez.SharedKernel", "IDomainEventDispatcher"),
            ("EricksonLopez.SharedKernel", "IEntity"),
            ("EricksonLopez.SharedKernel", "IEntity`1"),
            ("EricksonLopez.SharedKernel", "IEntityId"),
            ("EricksonLopez.SharedKernel", "IEntityId`1"),
            ("EricksonLopez.SharedKernel", "IHasDomainEvents"),
            ("EricksonLopez.SharedKernel", "OperationTimeContext"),

            // EricksonLopez.SharedKernel.Persistence (7)
            ("EricksonLopez.SharedKernel.Persistence", "AuditAttribute"),
            ("EricksonLopez.SharedKernel.Persistence", "AuditFieldType"),
            ("EricksonLopez.SharedKernel.Persistence", "ColumnAttribute"),
            ("EricksonLopez.SharedKernel.Persistence", "EntityMetadata"),
            ("EricksonLopez.SharedKernel.Persistence", "PropertyMetadata"),
            ("EricksonLopez.SharedKernel.Persistence", "TableAttribute"),
            ("EricksonLopez.SharedKernel.Persistence", "TenantScopedAttribute"),

            // EricksonLopez.SharedKernel.Dapper (7)
            ("EricksonLopez.SharedKernel.Dapper", "DapperBclTypeHandlerRegistry"),
            ("EricksonLopez.SharedKernel.Dapper", "DapperStrongIdRegistry"),
            ("EricksonLopez.SharedKernel.Dapper", "DateOnlyTypeHandler"),
            ("EricksonLopez.SharedKernel.Dapper", "DateTimeOffsetTypeHandler"),
            ("EricksonLopez.SharedKernel.Dapper", "EntityIdTypeHandler`1"),
            ("EricksonLopez.SharedKernel.Dapper", "StrongIdTypeHandler`2"),
            ("EricksonLopez.SharedKernel.Dapper", "TimeOnlyTypeHandler"),

            // EricksonLopez.SharedKernel.EntityFrameworkCore (7)
            ("EricksonLopez.SharedKernel.EntityFrameworkCore", "DomainEventDispatchTiming"),
            ("EricksonLopez.SharedKernel.EntityFrameworkCore", "DomainEventsInterceptor"),
            ("EricksonLopez.SharedKernel.EntityFrameworkCore", "EntityEqualityComparer"),
            ("EricksonLopez.SharedKernel.EntityFrameworkCore", "EntityEqualityComparer`1"),
            ("EricksonLopez.SharedKernel.EntityFrameworkCore", "SharedKernelEntityFrameworkServiceCollectionExtensions"),
            ("EricksonLopez.SharedKernel.EntityFrameworkCore", "SharedKernelModelConfigurationExtensions"),
            ("EricksonLopez.SharedKernel.EntityFrameworkCore", "StrongIdValueConverter`2"),

            // EricksonLopez.SharedKernel.Json (3)
            ("EricksonLopez.SharedKernel.Json", "SharedKernelJsonModifiers"),
            ("EricksonLopez.SharedKernel.Json", "StrongIdJsonConverter`2"),
            ("EricksonLopez.SharedKernel.Json", "StrongIdJsonConverterFactory"),

            // EricksonLopez.SharedKernel.OpenTelemetry (3)
            ("EricksonLopez.SharedKernel.OpenTelemetry", "OpenTelemetryDomainEventDispatcher"),
            ("EricksonLopez.SharedKernel.OpenTelemetry", "SharedKernelInstrumentation"),
            ("EricksonLopez.SharedKernel.OpenTelemetry", "SharedKernelOpenTelemetryExtensions"),

            // EricksonLopez.SharedKernel.SourceGenerators (2)
            ("EricksonLopez.SharedKernel.SourceGenerators", "DapperRegistrationGenerator"),
            ("EricksonLopez.SharedKernel.SourceGenerators", "MetadataSourceGenerator"),

            // EricksonLopez.SharedKernel.Testing (2)
            ("EricksonLopez.SharedKernel.Testing", "AggregateRootTestExtensions"),
            ("EricksonLopez.SharedKernel.Testing", "DomainEventCollector")
        };

        var discovered = DiscoverExportedPublicTypes();
        var discoveredPairs = discovered.Select(static x => (x.Package, x.TypeName)).ToHashSet();

        foreach (var (pkg, ns, name) in discovered)
        {
            _output.WriteLine($"  [{pkg}] {ns}.{name}");
        }

        var unexpected = discoveredPairs.Except(expectedPublicTypes).Select(static x => $"{x.Package}:{x.TypeName}").ToList();
        var missing = expectedPublicTypes.Except(discoveredPairs).Select(static x => $"{x.Package}:{x.TypeName}").ToList();

        unexpected.Should().BeEmpty(because: "No accidental or unreviewed public types may be exposed by production packages.");
        missing.Should().BeEmpty(because: "All documented public API surface types must remain exported.");
    }

    [Fact]
    public void ProductionClasses_WhenNonAbstract_MustBeSealedExceptStrongIdValueConverter()
    {
        var unsealedViolations = new List<string>();
        var exemptedTypeFullName = "EricksonLopez.SharedKernel.EntityFrameworkCore.StrongIdValueConverter`2";

        foreach (var (pkgName, asm) in GetRuntimeProductionAssemblies())
        {
            foreach (var type in asm.GetTypes())
            {
                if (!type.IsClass || type.IsAbstract || type.IsSealed)
                {
                    continue;
                }

                if (type.GetCustomAttributes(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), inherit: false).Length > 0)
                {
                    continue;
                }

                if (string.Equals(type.FullName, exemptedTypeFullName, StringComparison.Ordinal))
                {
                    continue;
                }

                if (type.Namespace is not null && !type.Namespace.StartsWith("EricksonLopez.", StringComparison.Ordinal))
                {
                    continue;
                }

                unsealedViolations.Add($"[{pkgName}] {type.FullName}");
            }
        }

        var sourceGenDll = ResolveSourceGeneratorsAssemblyPath(FindRepoRoot());
        using (var peStream = File.OpenRead(sourceGenDll))
        using (var peReader = new System.Reflection.PortableExecutable.PEReader(peStream))
        {
            var metaReader = peReader.GetMetadataReader();
            foreach (var handle in metaReader.TypeDefinitions)
            {
                var td = metaReader.GetTypeDefinition(handle);
                var name = metaReader.GetString(td.Name);
                var ns = metaReader.GetString(td.Namespace);
                if (name == "<Module>" || !ns.StartsWith("EricksonLopez.", StringComparison.Ordinal))
                {
                    continue;
                }

                var isInterface = (td.Attributes & TypeAttributes.Interface) != 0;
                var isAbstract = (td.Attributes & TypeAttributes.Abstract) != 0;
                var isSealed = (td.Attributes & TypeAttributes.Sealed) != 0;

                if (!isInterface && !isAbstract && !isSealed)
                {
                    unsealedViolations.Add($"[EricksonLopez.SharedKernel.SourceGenerators] {ns}.{name}");
                }
            }
        }

        unsealedViolations.Should().BeEmpty(
            because: "All non-abstract classes in src/ must be sealed (StrongIdValueConverter<,> is temporarily exempted until v6.0.0).");
    }

    [Fact]
    public void ProductionPublicTypes_RootNamespaces_MustMatchPackageRootOrApprovedExtensionNamespace()
    {
        var approvedFrameworkExtensionNamespaces = new HashSet<string>(StringComparer.Ordinal)
        {
            "Microsoft.Extensions.DependencyInjection",
            "Microsoft.EntityFrameworkCore"
        };

        var violations = new List<string>();
        foreach (var (pkgName, ns, typeName) in DiscoverExportedPublicTypes())
        {
            var matchesPackageRoot = string.Equals(ns, pkgName, StringComparison.Ordinal) ||
                                     ns.StartsWith(pkgName + ".", StringComparison.Ordinal);

            var isApprovedExtension = typeName.EndsWith("Extensions", StringComparison.Ordinal) &&
                                      approvedFrameworkExtensionNamespaces.Contains(ns);

            if (!matchesPackageRoot && !isApprovedExtension)
            {
                violations.Add($"[{pkgName}] {ns}.{typeName}");
            }
        }

        violations.Should().BeEmpty(
            because: "Every exported type must reside under its package root namespace or an approved framework extension namespace.");
    }

    [Fact]
    public void ProductionTypes_Fields_MustHaveZeroPublicMutableFields()
    {
        var violations = new List<string>();

        foreach (var (pkgName, asm) in GetRuntimeProductionAssemblies())
        {
            foreach (var type in asm.GetTypes())
            {
                if (type.IsEnum || type.GetCustomAttributes(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), inherit: false).Length > 0)
                {
                    continue;
                }

                foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                {
                    if (!field.IsInitOnly && !field.IsLiteral)
                    {
                        violations.Add($"[{pkgName}] {type.FullName}.{field.Name}");
                    }
                }
            }
        }

        var sourceGenDll = ResolveSourceGeneratorsAssemblyPath(FindRepoRoot());
        using (var peStream = File.OpenRead(sourceGenDll))
        using (var peReader = new System.Reflection.PortableExecutable.PEReader(peStream))
        {
            var metaReader = peReader.GetMetadataReader();
            foreach (var handle in metaReader.TypeDefinitions)
            {
                var td = metaReader.GetTypeDefinition(handle);
                var typeName = metaReader.GetString(td.Name);
                if (typeName.StartsWith('<'))
                {
                    continue;
                }

                foreach (var fh in td.GetFields())
                {
                    var fd = metaReader.GetFieldDefinition(fh);
                    var fieldName = metaReader.GetString(fd.Name);
                    if (fieldName.StartsWith('<'))
                    {
                        continue;
                    }

                    var access = fd.Attributes & FieldAttributes.FieldAccessMask;
                    var isInitOnly = (fd.Attributes & FieldAttributes.InitOnly) != 0;
                    var isLiteral = (fd.Attributes & FieldAttributes.Literal) != 0;
                    if (access == FieldAttributes.Public && !isInitOnly && !isLiteral)
                    {
                        violations.Add($"[EricksonLopez.SharedKernel.SourceGenerators] {typeName}.{fieldName}");
                    }
                }
            }
        }

        violations.Should().BeEmpty(
            because: "Production types must never expose mutable public fields.");
    }

    // VECTOR 3: Dependency Direction Strict Invariant Challenge

    [Fact]
    public void Challenge3A_CoreSharedKernel_MustNotReferencePersistenceOrAnyAdapter()
    {
        var coreAssembly = typeof(Entity<>).Assembly;

        var violations = ArchitectureReflectionVerifier.FindForbiddenDependencies(
            coreAssembly,
            "EricksonLopez.SharedKernel.Persistence",
            "EricksonLopez.SharedKernel.Dapper",
            "EricksonLopez.SharedKernel.EntityFrameworkCore",
            "EricksonLopez.SharedKernel.Json",
            "EricksonLopez.SharedKernel.OpenTelemetry",
            "Microsoft.EntityFrameworkCore",
            "Dapper",
            "Microsoft.AspNetCore",
            "System.Text.Json",
            "Newtonsoft.Json",
            "Microsoft.Extensions.DependencyInjection");

        violations.Should().BeEmpty(
            because: $"Tier 0 EricksonLopez.SharedKernel must have ZERO upward references: {string.Join(", ", violations)}");
    }

    [Fact]
    public void Challenge3B_Persistence_MustNotReferenceAnyInfrastructureAdapter()
    {
        var persistenceAssembly = typeof(TableAttribute).Assembly;

        var violations = ArchitectureReflectionVerifier.FindForbiddenDependencies(
            persistenceAssembly,
            "EricksonLopez.SharedKernel.Dapper",
            "EricksonLopez.SharedKernel.EntityFrameworkCore",
            "EricksonLopez.SharedKernel.Json",
            "EricksonLopez.SharedKernel.OpenTelemetry",
            "Microsoft.EntityFrameworkCore",
            "Dapper");

        violations.Should().BeEmpty(
            because: "EricksonLopez.SharedKernel.Persistence must not reference any database adapter or ORM.");
    }
}
