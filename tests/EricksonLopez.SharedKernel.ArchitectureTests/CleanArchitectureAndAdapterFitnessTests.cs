// Copyright © Erickson Lopez. MIT License.
using System;
using System.Reflection;
using AwesomeAssertions;
using EricksonLopez.Events.Contracts;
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
using EricksonLopez.SharedKernel.Testing;
using Xunit;

namespace EricksonLopez.SharedKernel.ArchitectureTests;

/// <summary>
/// Architecture and fitness tests validating Clean Architecture dependency directions
/// across all adapter packages and simulated consumer bounded contexts.
/// </summary>
public sealed class CleanArchitectureAndAdapterFitnessTests
{
    private static readonly Assembly PersistenceAssembly = typeof(TableAttribute).Assembly;
    private static readonly Assembly DapperAssembly = typeof(StrongIdTypeHandler<,>).Assembly;
    private static readonly Assembly EfCoreAssembly = typeof(DomainEventsInterceptor).Assembly;
    private static readonly Assembly JsonAssembly = typeof(SharedKernelJsonModifiers).Assembly;
    private static readonly Assembly OTelAssembly = typeof(SharedKernelInstrumentation).Assembly;
    private static readonly Assembly TestingAssembly = typeof(DomainEventCollector).Assembly;
    private static readonly Assembly ConsumerDomainsAssembly = typeof(Order).Assembly;

    [Fact]
    public void Persistence_MustNotDependOn_InfrastructureAdaptersOrPresentation()
    {
        var violations = ArchitectureReflectionVerifier.FindForbiddenDependencies(
            PersistenceAssembly,
            "Microsoft.EntityFrameworkCore",
            "Dapper",
            "Microsoft.AspNetCore",
            "System.Text.Json",
            "Newtonsoft.Json",
            "MediatR",
            "EricksonLopez.SharedKernel.EntityFrameworkCore",
            "EricksonLopez.SharedKernel.Dapper",
            "EricksonLopez.SharedKernel.Json",
            "EricksonLopez.SharedKernel.OpenTelemetry");

        violations.Should().BeEmpty(
            because: "EricksonLopez.SharedKernel.Persistence must only depend on EricksonLopez.SharedKernel and the BCL.");
    }

    [Fact]
    public void DapperAdapter_MustNotDependOn_EntityFrameworkCoreOrPresentation()
    {
        var violations = ArchitectureReflectionVerifier.FindForbiddenDependencies(
            DapperAssembly,
            "Microsoft.EntityFrameworkCore",
            "EricksonLopez.SharedKernel.EntityFrameworkCore",
            "Microsoft.AspNetCore",
            "MediatR");

        violations.Should().BeEmpty(
            because: "Dapper integration package must never depend on EntityFrameworkCore or presentation layers.");
    }

    [Fact]
    public void EntityFrameworkCoreAdapter_MustNotDependOn_DapperOrPresentation()
    {
        var violations = ArchitectureReflectionVerifier.FindForbiddenDependencies(
            EfCoreAssembly,
            "Dapper",
            "EricksonLopez.SharedKernel.Dapper",
            "Microsoft.AspNetCore",
            "MediatR");

        violations.Should().BeEmpty(
            because: "EF Core integration package must never depend on Dapper or presentation layers.");
    }

    [Fact]
    public void JsonAdapter_MustNotDependOn_EntityFrameworkCoreOrDapper()
    {
        var violations = ArchitectureReflectionVerifier.FindForbiddenDependencies(
            JsonAssembly,
            "Microsoft.EntityFrameworkCore",
            "EricksonLopez.SharedKernel.EntityFrameworkCore",
            "Dapper",
            "EricksonLopez.SharedKernel.Dapper",
            "Microsoft.AspNetCore");

        violations.Should().BeEmpty(
            because: "JSON serialization package must never reference ORM infrastructure or presentation layers.");
    }

    [Fact]
    public void OpenTelemetryAdapter_MustNotDependOn_EntityFrameworkCoreOrDapper()
    {
        var violations = ArchitectureReflectionVerifier.FindForbiddenDependencies(
            OTelAssembly,
            "Microsoft.EntityFrameworkCore",
            "EricksonLopez.SharedKernel.EntityFrameworkCore",
            "Dapper",
            "EricksonLopez.SharedKernel.Dapper",
            "Microsoft.AspNetCore");

        violations.Should().BeEmpty(
            because: "OpenTelemetry tracing package must never reference ORMs or presentation layers.");
    }

    [Fact]
    public void L0Core_MustNotDependOn_PersistenceAdaptersOrInfrastructure()
    {
        var coreAssembly = typeof(Entity<>).Assembly;
        var violations = ArchitectureReflectionVerifier.FindForbiddenDependencies(
            coreAssembly,
            "EricksonLopez.SharedKernel.Persistence",
            "EricksonLopez.SharedKernel.Dapper",
            "EricksonLopez.SharedKernel.EntityFrameworkCore",
            "EricksonLopez.SharedKernel.Json",
            "EricksonLopez.SharedKernel.OpenTelemetry",
            "EricksonLopez.SharedKernel.Testing",
            "EricksonLopez.DomainPrimitives",
            "Microsoft.EntityFrameworkCore",
            "Dapper",
            "Microsoft.Extensions",
            "Microsoft.AspNetCore",
            "System.Data",
            "System.Text.Json",
            "Newtonsoft.Json",
            "OpenTelemetry");

        violations.Should().BeEmpty(
            because: "L0 Core must have zero dependencies on L0.5 Persistence, infrastructure adapters, ORMs, or DI.");
    }

    [Fact]
    public void L05Persistence_MustNotDependOn_AdaptersSerializationOrDataProviders()
    {
        var violations = ArchitectureReflectionVerifier.FindForbiddenDependencies(
            PersistenceAssembly,
            "EricksonLopez.SharedKernel.Dapper",
            "EricksonLopez.SharedKernel.EntityFrameworkCore",
            "EricksonLopez.SharedKernel.Json",
            "EricksonLopez.SharedKernel.OpenTelemetry",
            "EricksonLopez.SharedKernel.Testing",
            "Microsoft.EntityFrameworkCore",
            "Dapper",
            "Microsoft.Extensions",
            "Microsoft.AspNetCore",
            "System.Data",
            "System.Text.Json",
            "Newtonsoft.Json",
            "OpenTelemetry");

        violations.Should().BeEmpty(
            because: "L0.5 Persistence metadata must only depend on L0 Core and the BCL.");
    }

    [Fact]
    public void AdapterPackages_AcrossAllAdapters_HaveZeroLateralAdapterCoupling()
    {
        var adapters = new (string Name, Assembly Assembly, string[] Forbidden)[]
        {
            ("Dapper", DapperAssembly, ["EricksonLopez.SharedKernel.EntityFrameworkCore", "EricksonLopez.SharedKernel.Json", "EricksonLopez.SharedKernel.OpenTelemetry", "EricksonLopez.SharedKernel.Testing", "EricksonLopez.SharedKernel.Persistence", "Microsoft.EntityFrameworkCore", "OpenTelemetry"]),
            ("EntityFrameworkCore", EfCoreAssembly, ["EricksonLopez.SharedKernel.Dapper", "EricksonLopez.SharedKernel.Json", "EricksonLopez.SharedKernel.OpenTelemetry", "EricksonLopez.SharedKernel.Testing", "EricksonLopez.SharedKernel.Persistence", "Dapper", "OpenTelemetry"]),
            ("Json", JsonAssembly, ["EricksonLopez.SharedKernel.Dapper", "EricksonLopez.SharedKernel.EntityFrameworkCore", "EricksonLopez.SharedKernel.OpenTelemetry", "EricksonLopez.SharedKernel.Testing", "EricksonLopez.SharedKernel.Persistence", "Dapper", "Microsoft.EntityFrameworkCore", "OpenTelemetry"]),
            ("OpenTelemetry", OTelAssembly, ["EricksonLopez.SharedKernel.Dapper", "EricksonLopez.SharedKernel.EntityFrameworkCore", "EricksonLopez.SharedKernel.Json", "EricksonLopez.SharedKernel.Testing", "EricksonLopez.SharedKernel.Persistence", "Dapper", "Microsoft.EntityFrameworkCore"]),
            ("Testing", TestingAssembly, ["EricksonLopez.SharedKernel.Dapper", "EricksonLopez.SharedKernel.EntityFrameworkCore", "EricksonLopez.SharedKernel.Json", "EricksonLopez.SharedKernel.OpenTelemetry", "EricksonLopez.SharedKernel.Persistence", "Dapper", "Microsoft.EntityFrameworkCore", "OpenTelemetry"])
        };

        foreach (var (name, assembly, forbidden) in adapters)
        {
            var violations = ArchitectureReflectionVerifier.FindForbiddenDependencies(assembly, forbidden);
            violations.Should().BeEmpty(
                because: $"Adapter '{name}' must have zero lateral coupling to sibling adapters or infrastructure: {string.Join(", ", violations)}");
        }
    }

    [Fact]
    public void ConsumerDomains_Sales_MustNotDependOn_OtherBoundedContexts()
    {
        var violations = ArchitectureReflectionVerifier.FindForbiddenDependencies(
            ConsumerDomainsAssembly,
            static t => string.Equals(ArchitectureReflectionVerifier.GetEffectiveNamespace(t), "EricksonLopez.SharedKernel.ConsumerDomains.Sales", StringComparison.Ordinal),
            "EricksonLopez.SharedKernel.ConsumerDomains.Purchases",
            "EricksonLopez.SharedKernel.ConsumerDomains.Inventory",
            "EricksonLopez.SharedKernel.ConsumerDomains.Accounting",
            "EricksonLopez.SharedKernel.ConsumerDomains.Identity");

        violations.Should().BeEmpty(
            because: "Sales bounded context must maintain ubiquitous language isolation from other contexts.");
    }

    [Fact]
    public void ConsumerDomains_Purchases_MustNotDependOn_OtherBoundedContexts()
    {
        var violations = ArchitectureReflectionVerifier.FindForbiddenDependencies(
            ConsumerDomainsAssembly,
            static t => string.Equals(ArchitectureReflectionVerifier.GetEffectiveNamespace(t), "EricksonLopez.SharedKernel.ConsumerDomains.Purchases", StringComparison.Ordinal),
            "EricksonLopez.SharedKernel.ConsumerDomains.Sales",
            "EricksonLopez.SharedKernel.ConsumerDomains.Inventory",
            "EricksonLopez.SharedKernel.ConsumerDomains.Accounting",
            "EricksonLopez.SharedKernel.ConsumerDomains.Identity");

        violations.Should().BeEmpty(
            because: "Purchases bounded context must maintain ubiquitous language isolation from other contexts.");
    }

    [Fact]
    public void ConsumerDomains_Inventory_MustNotDependOn_OtherBoundedContexts()
    {
        var violations = ArchitectureReflectionVerifier.FindForbiddenDependencies(
            ConsumerDomainsAssembly,
            static t => string.Equals(ArchitectureReflectionVerifier.GetEffectiveNamespace(t), "EricksonLopez.SharedKernel.ConsumerDomains.Inventory", StringComparison.Ordinal),
            "EricksonLopez.SharedKernel.ConsumerDomains.Sales",
            "EricksonLopez.SharedKernel.ConsumerDomains.Purchases",
            "EricksonLopez.SharedKernel.ConsumerDomains.Accounting",
            "EricksonLopez.SharedKernel.ConsumerDomains.Identity");

        violations.Should().BeEmpty(
            because: "Inventory bounded context must maintain ubiquitous language isolation from other contexts.");
    }

    [Fact]
    public void ConsumerDomains_Accounting_MustNotDependOn_OtherBoundedContexts()
    {
        var violations = ArchitectureReflectionVerifier.FindForbiddenDependencies(
            ConsumerDomainsAssembly,
            static t => string.Equals(ArchitectureReflectionVerifier.GetEffectiveNamespace(t), "EricksonLopez.SharedKernel.ConsumerDomains.Accounting", StringComparison.Ordinal),
            "EricksonLopez.SharedKernel.ConsumerDomains.Sales",
            "EricksonLopez.SharedKernel.ConsumerDomains.Purchases",
            "EricksonLopez.SharedKernel.ConsumerDomains.Inventory",
            "EricksonLopez.SharedKernel.ConsumerDomains.Identity");

        violations.Should().BeEmpty(
            because: "Accounting bounded context must maintain ubiquitous language isolation from other contexts.");
    }

    [Fact]
    public void ConsumerDomains_Identity_MustNotDependOn_OtherBoundedContexts()
    {
        var violations = ArchitectureReflectionVerifier.FindForbiddenDependencies(
            ConsumerDomainsAssembly,
            static t => string.Equals(ArchitectureReflectionVerifier.GetEffectiveNamespace(t), "EricksonLopez.SharedKernel.ConsumerDomains.Identity", StringComparison.Ordinal),
            "EricksonLopez.SharedKernel.ConsumerDomains.Sales",
            "EricksonLopez.SharedKernel.ConsumerDomains.Purchases",
            "EricksonLopez.SharedKernel.ConsumerDomains.Inventory",
            "EricksonLopez.SharedKernel.ConsumerDomains.Accounting");

        violations.Should().BeEmpty(
            because: "Identity bounded context must maintain ubiquitous language isolation from other contexts.");
    }

    [Fact]
    public void ConsumerDomains_MustNotDependOn_ProhibitedAdapters()
    {
        var violations = ArchitectureReflectionVerifier.FindForbiddenDependencies(
            ConsumerDomainsAssembly,
            "Microsoft.EntityFrameworkCore",
            "Dapper",
            "Microsoft.AspNetCore",
            "EricksonLopez.SharedKernel.EntityFrameworkCore",
            "EricksonLopez.SharedKernel.Dapper",
            "EricksonLopez.SharedKernel.Json",
            "EricksonLopez.SharedKernel.OpenTelemetry");

        violations.Should().BeEmpty(
            because: "Consumer domain entities must only reference Tier 0 SharedKernel and Persistence metadata.");
    }

    [Fact]
    public void ConsumerDomains_AllAggregateRoots_MustInheritAggregateRootBaseAndImplementIAggregateRoot()
    {
        var aggregateRoots = new[]
        {
            typeof(Order),
            typeof(PurchaseOrder),
            typeof(InventoryItem),
            typeof(JournalEntry),
            typeof(User)
        };

        foreach (var agg in aggregateRoots)
        {
            typeof(IAggregateRoot).IsAssignableFrom(agg).Should().BeTrue(
                because: $"{agg.Name} must implement IAggregateRoot.");

            var baseType = agg.BaseType;
            while (baseType is not null && baseType != typeof(object))
            {
                if (baseType.IsGenericType && baseType.GetGenericTypeDefinition() == typeof(AggregateRoot<>))
                    break;
                baseType = baseType.BaseType;
            }

            baseType.Should().NotBeNull(because: $"{agg.Name} must inherit from AggregateRoot<TId>");
        }
    }
}
