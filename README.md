# EricksonLopez.SharedKernel

Zero-allocation Domain-Driven Design (DDD) and Clean Architecture foundational abstractions for .NET 10.

[![CI](https://img.shields.io/github/actions/workflow/status/ericksonlopezf/dotnet-shared-kernel/ci.yml?branch=main&style=for-the-badge&logo=githubactions&logoColor=white&label=CI)](https://github.com/ericksonlopezf/dotnet-shared-kernel/actions)
[![Coverage](https://img.shields.io/codecov/c/github/ericksonlopezf/dotnet-shared-kernel?style=for-the-badge&logo=codecov&logoColor=white)](https://codecov.io/gh/ericksonlopezf/dotnet-shared-kernel)
[![Quality Gate](https://img.shields.io/sonar/quality_gate/ericksonlopezf_dotnet-shared-kernel?server=https%3A%2F%2Fsonarcloud.io&style=for-the-badge&logo=sonarcloud&logoColor=white)](https://sonarcloud.io/summary/new_code?id=ericksonlopezf_dotnet-shared-kernel)
[![Mutation Gate](https://img.shields.io/badge/Stryker_Gate-%E2%89%A595%25-brightgreen?style=for-the-badge&logo=stryker&logoColor=white)](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/mutation-score.md)
[![NuGet](https://img.shields.io/nuget/v/EricksonLopez.SharedKernel?style=for-the-badge&logo=nuget&logoColor=white&color=512BD4)](https://www.nuget.org/packages/EricksonLopez.SharedKernel)
[![NuGet Downloads](https://img.shields.io/nuget/dt/EricksonLopez.SharedKernel?style=for-the-badge&logo=nuget&logoColor=white&color=004880)](https://www.nuget.org/packages/EricksonLopez.SharedKernel)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg?style=for-the-badge)](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/LICENSE)
[![.NET](https://img.shields.io/badge/.NET_10_LTS-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com)
[![NativeAOT](https://img.shields.io/badge/NativeAOT-Partial_(Core_100%25)-yellowgreen?style=for-the-badge)](https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot)

---

**EricksonLopez.SharedKernel** is the foundational **Tier-0** substrate for modern `.NET 10 LTS` (`net10.0`) enterprise applications. It provides high-performance Domain-Driven Design (DDD) building blocks, lazy aggregate root domain event collection, Clean Architecture port contracts, Native AOT-friendly Dapper TypeHandler adapters, Entity Framework Core interceptors, compile-time persistence metadata, and Roslyn incremental source generators.

---

## Table of Contents

- [What Problem It Solves](#-what-problem-it-solves)
- [Key Features](#-key-features)
- [Ecosystem](#-ecosystem)
- [Documentation](#-documentation)
  - [Interactive Showcase (Levels 00 to 11)](#-step-by-step-interactive-showcase-levels-00-to-11)
  - [Technical Reference & Architecture Guides](#-technical-reference--architecture-guides)
- [Installation](#-installation)
- [Quick Start](#-quick-start)
  - [1. Defining Strongly-Typed IDs](#1-defining-strongly-typed-ids)
  - [2. Modeling Entities and Aggregate Roots](#2-modeling-entities-and-aggregate-roots)
  - [3. Raising and Draining Domain Events](#3-raising-and-draining-domain-events)
  - [4. Entity Framework Core Integration](#4-entity-framework-core-integration)
  - [5. Dapper Native AOT Type Registration](#5-dapper-native-aot-type-registration)
- [Core Use Cases](#-core-use-cases)
  - [Use Case 1: Pure Domain Model with Invariant Protection & Factory Methods](#use-case-1-pure-domain-model-with-invariant-protection--factory-methods)
  - [Use Case 2: Multi-Step Aggregate Workflow with Domain Event Inception](#use-case-2-multi-step-aggregate-workflow-with-domain-event-inception)
  - [Use Case 3: Clean Architecture CQRS Handler with Polymorphic Event Draining](#use-case-3-clean-architecture-cqrs-handler-with-polymorphic-event-draining)
  - [Use Case 4: Zero-Allocation Dapper Strongly-Typed ID Persistence](#use-case-4-zero-allocation-dapper-strongly-typed-id-persistence)
  - [Use Case 5: Compile-Time Persistence Metadata for Zero-Reflection Mapping](#use-case-5-compile-time-persistence-metadata-for-zero-reflection-mapping)
  - [Use Case 6: Distributed OpenTelemetry Activity Tracing & Metrics](#use-case-6-distributed-opentelemetry-activity-tracing--metrics)
- [Configuration & Integrations](#-configuration--integrations)
  - [Entity Framework Core Configuration](#entity-framework-core-configuration)
  - [Dapper Type Handlers & Source Generation](#dapper-type-handlers--source-generation)
  - [Compile-Time Persistence Metadata & Source Generation](#compile-time-persistence-metadata--source-generation)
  - [System.Text.Json Serialization](#systemtextjson-serialization)
  - [OpenTelemetry Tracing & Metrics](#opentelemetry-tracing--metrics)
  - [Roslyn Incremental Source Generators](#roslyn-incremental-source-generators)
- [Testing & Quality](#-testing--quality)
  - [Domain Event Assertions & Collector](#domain-event-assertions--collector)
  - [Asynchronous Testing Safety](#asynchronous-testing-safety)
  - [Mutation Testing & Quality Gates](#mutation-testing--quality-gates)
- [Performance Benchmarks](#-performance-benchmarks)
  - [Primary Operations Benchmark](#primary-operations-benchmark)
  - [Competitive Parity Benchmark (vs Ardalis.SharedKernel)](#competitive-parity-benchmark-vs-ardalissharedkernel)
- [Compatibility & Technical Matrix](#-compatibility--technical-matrix)
  - [Target Frameworks & Native AOT Support](#target-frameworks--native-aot-support)
  - [Reflection-Free AOT API Alternatives](#reflection-free-aot-api-alternatives)
- [Architecture & Design Principles](#-architecture--design-principles)
  - [Clean Architecture Boundary Flow](#clean-architecture-boundary-flow)
  - [Aggregate Lifecycle & Lazy Domain Event Buffer](#aggregate-lifecycle--lazy-domain-event-buffer)
  - [Core Invariants & Sovereign Boundaries](#core-invariants--sovereign-boundaries)
- [Best Practices & Anti-Patterns](#-best-practices--anti-patterns)
- [Troubleshooting & Common Pitfalls](#-troubleshooting--common-pitfalls)
- [Part of the EricksonLopez Ecosystem](#-part-of-the-ericksonlopez-ecosystem)
- [Contributing](#-contributing)
- [License](#-license)

---

## 🎯 What Problem It Solves

Enterprise Domain-Driven Design (DDD) implementations frequently suffer from architectural friction, excessive GC allocations, and framework tight coupling:

1. **Primitive Obsession & Parameter Transposition Bugs:**
   Passing raw `Guid` or `int` identifiers across service boundaries allows accidentally supplying a `customerId` where an `orderId` was expected without triggering compile-time errors.
2. **Eager Memory Allocation on Read Paths:**
   Traditional DDD frameworks eagerly instantiate event collections (`new List<IDomainEvent>()`) inside the entity constructor. When hydrating tens of thousands of query records from a database, this produces massive Gen0/Gen1 GC heap pressure.
3. **ORM & Framework Coupling:**
   Polluting pure domain entities with ORM-specific base classes, change tracking interfaces, or serialization annotations compromises domain purity and blocks Native AOT trimming.
4. **Data Access Boilerplate:**
   Mapping strongly-typed identifiers and BCL date/time types in Dapper traditionally requires reflection or custom boilerplate, which breaks Native AOT compilation.
5. **Runtime Reflection Overhead:**
   Dynamic reflection in type mappers, serialization handlers, and event dispatchers degrades startup performance and causes `IL2026` / `IL3050` trimming warnings during Native AOT publishing.

### How `EricksonLopez.SharedKernel` Solves This

- **Zero-Allocation Struct Identifiers:** Strongly-typed IDs implement `IStrongId<TSelf, TValue>` (from `EricksonLopez.DomainPrimitives.Abstractions 4.0.0`) or `IEntityId<TSelf>` (from `EricksonLopez.SharedKernel`) as `readonly record struct` instances, generating **0 B heap allocation**.
- **Lazy Domain Event Backing:** Event buffers remain `null` until the first domain event is explicitly raised. Read-only entity hydration produces **0 B event overhead**.
- **Atomic Event Draining & Rollback Restoration:** `DrainDomainEvents()` atomically detaches and snapshots recorded events in a single operation (`DomainEvents` provides a non-destructive snapshot, `ClearDomainEvents()` discards pending events, and `RequeueDomainEvents()` restores events on rollback).
- **Sovereign Port Contracts:** Pure domain port contracts (`IEntity<TId>`, `IAggregateRoot`, `IHasDomainEvents`, `IDomainEventDispatcher`) with zero third-party dependencies (strictly BCL and Tier-0 `EricksonLopez.Events.Contracts 3.0.0`), completely decoupled from persistence engines.
- **Native AOT Dapper Type Handlers:** Zero-allocation parameter mapping and reading for strongly-typed identifiers (`StrongIdTypeHandler<,>`, `EntityIdTypeHandler<TId>`) and BCL date/time types (`DapperBclTypeHandlerRegistry`) via `EricksonLopez.SharedKernel.Dapper`.
- **Compile-Time Persistence Metadata:** `EricksonLopez.SharedKernel.Persistence` and `MetadataSourceGenerator` provide static table, column, audit, and tenant metadata without runtime reflection (ADR-037).
- **Native AOT & Trimming Discipline:** Runtime packages target `IsAotCompatible=true` and `IsTrimmable=true`, while reflection-based convenience APIs (`RegisterFromAssembly*`, `RegisterByConvention`, `ConfigureStrongIdsFromAssembly*`, `StrongIdJsonConverter*`) are explicitly gated with `[RequiresDynamicCode]` and `[RequiresUnreferencedCode]`.

---

## ⚡ Key Features

- 🚀 **Zero-Allocation Identity Envelope**: Strongly-typed entity identifiers modeled as `readonly record struct` with compile-time type safety.
- 📦 **Lazy Domain Event Storage**: Zero GC heap allocations on read-only entity queries and hydration paths.
- ⚡ **Zero-Allocation Dapper Type Handlers**: Ultra-fast Native AOT parameter mapping and reading via `EricksonLopez.SharedKernel.Dapper`.
- 🧩 **EF Core Domain Event Interceptors**: Transparent domain event extraction and dispatching on `SaveChangesAsync`.
- 🛡️ **Roslyn Incremental Source Generators**: Compile-time code generation for zero-reflection Dapper registrations and domain metadata.
- 🏛️ **Compile-Time Persistence Metadata**: Explicit `[Table]`, `[Column]`, `[TenantScoped]`, and `[Audit]` schema descriptors for AOT persistence (ADR-037).
- 📊 **First-Class OpenTelemetry**: Distributed Activity tracing and BCL `System.Diagnostics.Metrics` instrumentation.
- 🧪 **Declarative Test Doubles & Assertions**: Fluent domain event assertion helpers (`DomainEventCollector`) for xUnit, NUnit, and MSTest.
- 🌐 **Native AOT & Trimmable**: Runtime packages compile with `<IsAotCompatible>true</IsAotCompatible>` and `<IsTrimmable>true</IsTrimmable>` on `.NET 10 LTS` (`net10.0`) (with reflection convenience APIs explicitly gated by `[RequiresDynamicCode]`/`[RequiresUnreferencedCode]`).

---

## 📦 Ecosystem

| Package | Version | Description |
|---|---|---|
| [`EricksonLopez.SharedKernel`](https://www.nuget.org/packages/EricksonLopez.SharedKernel) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.SharedKernel?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.SharedKernel) | Core Tier-0 DDD primitives (`Entity<TId>`, `AggregateRoot<TId>`, `DomainEvent`, `IHasDomainEvents`, `IEntityId<TSelf>`, `OperationTimeContext`) |
| [`EricksonLopez.SharedKernel.EntityFrameworkCore`](https://www.nuget.org/packages/EricksonLopez.SharedKernel.EntityFrameworkCore) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.SharedKernel.EntityFrameworkCore?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.SharedKernel.EntityFrameworkCore) | EF Core `DomainEventsInterceptor` and Native AOT `StrongIdValueConverter` model extensions |
| [`EricksonLopez.SharedKernel.Dapper`](https://www.nuget.org/packages/EricksonLopez.SharedKernel.Dapper) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.SharedKernel.Dapper?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.SharedKernel.Dapper) | Native AOT Dapper TypeHandler adapters and BCL date/time handlers |
| [`EricksonLopez.SharedKernel.Json`](https://www.nuget.org/packages/EricksonLopez.SharedKernel.Json) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.SharedKernel.Json?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.SharedKernel.Json) | `System.Text.Json` contract modifiers (`SharedKernelJsonModifiers`) and `IStrongId<,>` converters |
| [`EricksonLopez.SharedKernel.Persistence`](https://www.nuget.org/packages/EricksonLopez.SharedKernel.Persistence) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.SharedKernel.Persistence?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.SharedKernel.Persistence) | Compile-time persistence metadata descriptors (`[Table]`, `[Column]`, `[TenantScoped]`, `[Audit]`, `EntityMetadata`) for zero-reflection Native AOT data access |
| [`EricksonLopez.SharedKernel.SourceGenerators`](https://www.nuget.org/packages/EricksonLopez.SharedKernel.SourceGenerators) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.SharedKernel.SourceGenerators?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.SharedKernel.SourceGenerators) | Roslyn incremental source generators for compile-time Native AOT Dapper registrations and domain entity persistence metadata |
| [`EricksonLopez.SharedKernel.OpenTelemetry`](https://www.nuget.org/packages/EricksonLopez.SharedKernel.OpenTelemetry) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.SharedKernel.OpenTelemetry?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.SharedKernel.OpenTelemetry) | W3C distributed Activity context tracing and metrics for domain event dispatching |
| [`EricksonLopez.SharedKernel.Testing`](https://www.nuget.org/packages/EricksonLopez.SharedKernel.Testing) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.SharedKernel.Testing?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.SharedKernel.Testing) | Fluent assertions, event collectors, and test doubles for domain aggregate validation |

---

## 📚 Documentation

> 🌐 **Official Portal & Hubs:** [Library Landing](https://ericksonlopez.dev/libraries/shared-kernel/) · [Conceptual Docs](https://ericksonlopez.dev/docs/shared-kernel/) · [API Reference](https://ericksonlopez.dev/api-reference/shared-kernel/) · [GitHub Docs](https://github.com/ericksonlopezf/dotnet-shared-kernel/tree/main/docs) · [Showcase API Inventory](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/showcase/api-inventory.md) · [Functional Map](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/showcase/functional-map.md)

### 🎓 Step-by-Step Interactive Showcase (Levels 00 to 11)

Run all 12 levels non-interactively via `dotnet run --project samples/EricksonLopez.SharedKernel.Showcase/EricksonLopez.SharedKernel.Showcase.csproj -c Release -- --all`.

| Level | Topic | Description |
|---|---|---|
| [**Level 00**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/showcase/level-00-conceptual.md) | **Conceptual Overview & Principles** | Foundational Tier-0 DDD substrate, 8-package topology, and boundary guards |
| [**Level 01**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/showcase/level-01-quick-start.md) | **Quick Start** | Minimal `CustomerId`, `Customer` aggregate root, and atomic `DrainDomainEvents()` |
| [**Level 02**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/showcase/level-02-api-surface-explorer.md) | **Complete API Surface Explorer** | Overview of all public types and contracts across all 8 packages |
| [**Level 03**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/showcase/level-03-real-world-scenarios.md) | **Real-World Domain Scenarios** | `Order`/`OrderLine` invariants, semantic equality, and explicit/rehydration `DomainEvent` ctors |
| [**Level 04**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/showcase/level-04-entity-framework-core.md) | **Entity Framework Core Integration** | `DomainEventsInterceptor`, `ConfigureStrongId`, `IgnoreDomainEvents`, and `StrongIdValueConverter` |
| [**Level 05**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/showcase/level-05-performance-engineering.md) | **Performance Engineering & Testing SDK** | Zero-allocation hydration (`0 B`), `DomainEventCollector`, and `CollectEvents()` |
| [**Level 06**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/showcase/level-06-observability.md) | **Observability & OpenTelemetry** | `OpenTelemetryDomainEventDispatcher`, `ActivitySource` spans, and BCL metrics |
| [**Level 07**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/showcase/level-07-serialization.md) | **Serialization & `System.Text.Json`** | Native AOT `JsonSerializerContext` and `StrongIdJsonConverterFactory` |
| [**Level 08**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/showcase/level-08-dapper-data-access.md) | **Data Access & Dapper Type Handlers** | `DapperStrongIdRegistry` and zero-reflection `StrongIdTypeHandler<TSelf, TValue>` |
| [**Level 09**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/showcase/level-09-roslyn-source-generators.md) | **Roslyn Incremental Source Generators** | `DapperRegistrationGenerator` and `MetadataSourceGenerator` (`GeneratedMetadataRegistry`) |
| [**Level 10**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/showcase/level-10-enterprise-architecture.md) | **Enterprise Architecture & Bounded Contexts** | Cross-context references strictly by strongly-typed identity |
| [**Level 11**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/showcase/level-11-comprehensive-api-coverage.md) | **Comprehensive API Coverage Gate** | Complete verification of all overloads, properties, handlers, and extension methods |

### 📖 Technical Reference & Architecture Guides

- [**Quick Start (5-Minute Guide)**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/quickstart.md) — Immediate setup, `IStrongId` / `AggregateRoot`, and atomic event draining.
- [**Getting Started**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/getting-started.md) — Step-by-step introduction to Entities, Aggregates, Strong IDs, and Domain Events.
- [**API Inventory (9-Column AST)**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/showcase/api-inventory.md) — Exhaustive AST contract inventory across all 8 `src/` packages.
- [**Invariant Functional Map**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/showcase/functional-map.md) — Archetype I transitions, 5 formal invariant axes, and runtime sequence diagrams.
- [**Architecture & Invariants**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/architecture.md) — Complete Mermaid 12 architectural blueprint, memory models, and domain boundaries.
- [**Cookbook & Recipes**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/cookbook.md) — Production-ready recipes with problem, solution, complete code, best practices, and pitfalls.
- [**API Reference (Microsoft Learn Format)**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/api-reference.md) — 12-section contract documentation for every public API surface.
- [**Architectural Decision Records (ADRs)**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/adr/readme.md) — Formal ADRs documenting design rationale and rejected proposals.
- [**Technical Audit**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/audit.md) — Comprehensive technical audit, system invariants, and verification.
- [**Competitive Audit**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/competitive-audit.md) — In-depth market comparison vs Ardalis.SharedKernel and CSharpFunctionalExtensions.
- [**Features & Compatibility Matrix**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/features-matrix.md) — Complete `v5.0.0` package catalog, target frameworks, and Native AOT/trimming matrix.
- [**Testing & Quality Audit**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/quality-audit.md) — Verification topology, fast-path testing, and mutation metrics.
- [**Best Practices Guide**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/best-practices.md) — Recommended production patterns for microservices and domain logic.
- [**Anti-Patterns Guide**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/anti-patterns.md) — Unsafe patterns, state bugs, and architectural anti-patterns to avoid.
- [**Troubleshooting Guide**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/troubleshooting.md) — Common errors, root causes, and deterministic fixes.
- [**Internationalization (i18n)**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/internationalization.md) — Culture-invariant numeric and string parsing specifications.
- [**Migration Guide (`v5.0.0`)**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/migration-v5.md) — Step-by-step guide for upgrading from `4.0.0` and legacy shared kernel libraries.
- [**Allocation Analysis**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/analysis/allocations.md) — Memory benchmarks, struct layout, and zero-allocation mechanics.
- [**Mutation Score Policy**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/mutation-score.md) — Stryker.NET mutation gate thresholds (`high: 100`, `low: 98`, `break: 95`) and CI enforcement across all 8 packages.
- [**Package Reference**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/package-reference.md) — Full dependency graph and per-package metadata.
- [**Public API Specification**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/public-api.md) — Exhaustive inventory of all public types, methods, and contract signatures.
- [**Performance Guide**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/performance.md) — Optimization strategies and BenchmarkDotNet results for high-throughput enterprise systems.
- [**Frequently Asked Questions (FAQ)**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/faq.md) — Common questions regarding design decisions, migrations, and patterns.
- [**CI/CD & Build Pipeline**](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/ci-cd.md) — GitHub Actions workflows, automated releases, and supply chain security.

---

## 📥 Installation

Install the required packages using the .NET CLI:

### 1. Core Package (Required)

```bash
dotnet add package EricksonLopez.SharedKernel
```

### 2. Framework & Persistence Integrations (Optional)

```bash
# Entity Framework Core SaveChangesInterceptor & Value Converters
dotnet add package EricksonLopez.SharedKernel.EntityFrameworkCore

# Dapper Type Handlers & BCL date/time persistence
dotnet add package EricksonLopez.SharedKernel.Dapper

# System.Text.Json strongly-typed ID converters
dotnet add package EricksonLopez.SharedKernel.Json

# Compile-time persistence metadata descriptors for Native AOT data access
dotnet add package EricksonLopez.SharedKernel.Persistence

# OpenTelemetry Activity tracing and BCL metrics instrumentation
dotnet add package EricksonLopez.SharedKernel.OpenTelemetry
```

### 3. Roslyn Tooling & Testing Packages (Optional)

```bash
# Roslyn incremental source generators for AOT Dapper handlers and entity metadata
dotnet add package EricksonLopez.SharedKernel.SourceGenerators

# Fluent domain event testing assertions & collector
dotnet add package EricksonLopez.SharedKernel.Testing
```

---

## 🚀 Quick Start

### 1. Defining Strongly-Typed IDs

Implement `IStrongId<TSelf, TValue>` (from `EricksonLopez.DomainPrimitives.Abstractions 4.0.0`, used by `.Dapper`, `.EntityFrameworkCore`, `.Json`, and `DapperRegistrationGenerator`) or `IEntityId<TSelf>` (from `EricksonLopez.SharedKernel` for `Guid`-only IDs) as a `readonly record struct`:

```csharp
using System;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

public readonly record struct OrderId(Guid Value) : IStrongId<OrderId, Guid>
{
    public static string PrimitiveName => nameof(OrderId);
    public bool IsDefault => Value == Guid.Empty;
    public static OrderId Empty => new(Guid.Empty);
    public static OrderId Create() => new(Guid.CreateVersion7());
    public static OrderId Create(Guid value) => new(value);

    public static bool TryCreate(Guid value, out OrderId result, out PrimitiveError validationError)
    {
        result = new(value);
        validationError = default;
        return true;
    }
}

public readonly record struct CustomerId(Guid Value) : IStrongId<CustomerId, Guid>
{
    public static string PrimitiveName => nameof(CustomerId);
    public bool IsDefault => Value == Guid.Empty;
    public static CustomerId Empty => new(Guid.Empty);
    public static CustomerId Create() => new(Guid.CreateVersion7());
    public static CustomerId Create(Guid value) => new(value);

    public static bool TryCreate(Guid value, out CustomerId result, out PrimitiveError validationError)
    {
        result = new(value);
        validationError = default;
        return true;
    }
}
```

### 2. Modeling Entities and Aggregate Roots

Inherit from `AggregateRoot<TId>` to establish transactional consistency boundaries:

```csharp
using System;
using EricksonLopez.SharedKernel;

public sealed record OrderPlacedEvent(OrderId OrderId, CustomerId CustomerId, decimal TotalAmount) : DomainEvent;

public sealed class Order : AggregateRoot<OrderId>
{
    public CustomerId CustomerId { get; private set; }
    public decimal TotalAmount { get; private set; }

    // Protected constructor enforces factory-method instantiation
    private Order(OrderId id, CustomerId customerId, decimal totalAmount) : base(id)
    {
        CustomerId = customerId;
        TotalAmount = totalAmount;
    }

    public static Order Place(OrderId id, CustomerId customerId, decimal totalAmount)
    {
        if (totalAmount <= 0)
            throw new ArgumentOutOfRangeException(nameof(totalAmount), "Total amount must be greater than zero.");

        var order = new Order(id, customerId, totalAmount);
        order.RaiseDomainEvent(new OrderPlacedEvent(id, customerId, totalAmount));
        return order;
    }
}
```

### 3. Raising and Draining Domain Events

Extract domain events polymorphically via `DrainDomainEvents()`. It atomically snapshots and detaches all recorded events in a single operation:

```csharp
var order = Order.Place(OrderId.Create(), CustomerId.Create(), 250.00m);

// Drains and clears pending events atomically:
IReadOnlyList<IDomainEvent> events = order.DrainDomainEvents();

foreach (var domainEvent in events)
{
    Console.WriteLine($"Dispatched event {domainEvent.Id} occurred at {domainEvent.OccurredAt:O}");
}

// Subsequent call returns empty read-only list with 0 B allocation
Console.WriteLine($"Remaining events: {order.DrainDomainEvents().Count}"); // 0
```

### 4. Entity Framework Core Integration

Configure strongly-typed ID value converters and register the domain events interceptor:

```csharp
using Microsoft.EntityFrameworkCore;
using EricksonLopez.SharedKernel.EntityFrameworkCore;

public class ApplicationDbContext : DbContext
{
    public DbSet<Order> Orders => Set<Order>();

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Zero-reflection, Native AOT-safe strongly-typed ID mapping
        configurationBuilder
            .ConfigureStrongId<OrderId, Guid>()
            .ConfigureStrongId<CustomerId, Guid>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Defensive model convention: ignores DomainEvents and DrainDomainEvents on IHasDomainEvents entities
        modelBuilder.IgnoreDomainEvents();

        modelBuilder.Entity<Order>(builder =>
        {
            builder.HasKey(o => o.Id);
            builder.Property(o => o.TotalAmount).HasPrecision(18, 2);
        });
    }
}
```

### 5. Dapper Native AOT Type Registration

Register strongly-typed ID handlers during application bootstrap without reflection:

```csharp
using EricksonLopez.SharedKernel.Dapper;

// Application composition root / Program.cs:
DapperStrongIdRegistry.Register<OrderId, Guid>();
DapperStrongIdRegistry.Register<CustomerId, Guid>();
```

---

## 💡 Core Use Cases

### Use Case 1: Pure Domain Model with Invariant Protection & Factory Methods

Encapsulate domain rules and validate invariants within the domain entity itself before committing state changes:

```csharp
using System;
using EricksonLopez.SharedKernel;

public sealed record CustomerRegisteredEvent(CustomerId CustomerId, string Email) : DomainEvent;

public sealed class Customer : AggregateRoot<CustomerId>
{
    public string FullName { get; private set; }
    public string Email { get; private set; }
    public bool IsActive { get; private set; }

    private Customer(CustomerId id, string fullName, string email) : base(id)
    {
        FullName = fullName;
        Email = email;
        IsActive = true;
    }

    public static Customer Register(CustomerId id, string fullName, string email)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        if (!email.Contains('@'))
            throw new ArgumentException("Invalid email format.", nameof(email));

        var customer = new Customer(id, fullName, email);
        customer.RaiseDomainEvent(new CustomerRegisteredEvent(id, email));
        return customer;
    }
}
```

### Use Case 2: Multi-Step Aggregate Workflow with Domain Event Inception

Model rich business workflows where domain operations enforce state transition guards:

```csharp
using System;
using EricksonLopez.SharedKernel;

public sealed record OrderPaidEvent(OrderId OrderId, DateTimeOffset PaidAt) : DomainEvent;
public sealed record OrderCancelledEvent(OrderId OrderId, string Reason) : DomainEvent;

public enum OrderStatus { Pending = 0, Paid = 1, Cancelled = 2 }

public sealed class Order : AggregateRoot<OrderId>
{
    public OrderStatus Status { get; private set; } = OrderStatus.Pending;

    public Order(OrderId id) : base(id) { }

    public void MarkAsPaid()
    {
        if (Status != OrderStatus.Pending)
            throw new InvalidOperationException($"Cannot pay an order with status '{Status}'.");

        Status = OrderStatus.Paid;
        RaiseDomainEvent(new OrderPaidEvent(Id, DateTimeOffset.UtcNow));
    }

    public void Cancel(string reason)
    {
        if (Status == OrderStatus.Paid)
            throw new InvalidOperationException("Cannot cancel an order that has already been paid.");

        Status = OrderStatus.Cancelled;
        RaiseDomainEvent(new OrderCancelledEvent(Id, reason));
    }
}
```

### Use Case 3: Clean Architecture CQRS Handler with Polymorphic Event Draining

Decouple Application Use Cases from persistence engines by relying on pure contracts and outbox dispatchers:

```csharp
using System.Threading;
using System.Threading.Tasks;
using EricksonLopez.SharedKernel;

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(OrderId id, CancellationToken ct);
    Task UpdateAsync(Order order, CancellationToken ct);
}

public sealed class CompleteOrderCommandHandler
{
    private readonly IOrderRepository _repository;
    private readonly IDomainEventDispatcher _eventDispatcher;

    public CompleteOrderCommandHandler(
        IOrderRepository repository,
        IDomainEventDispatcher eventDispatcher)
    {
        _repository = repository;
        _eventDispatcher = eventDispatcher;
    }

    public async Task HandleAsync(OrderId orderId, CancellationToken ct)
    {
        var order = await _repository.GetByIdAsync(orderId, ct)
            ?? throw new System.Collections.Generic.KeyNotFoundException($"Order '{orderId.Value}' not found.");

        order.MarkAsPaid();

        await _repository.UpdateAsync(order, ct);

        // Atomically drain events recorded during the transaction
        var pendingEvents = order.DrainDomainEvents();
        if (pendingEvents.Count > 0)
        {
            await _eventDispatcher.DispatchAsync(pendingEvents, ct);
        }
    }
}
```

### Use Case 4: Zero-Allocation Dapper Strongly-Typed ID Persistence

Execute queries with strongly-typed identifiers and BCL date/time types mapped natively:

```csharp
using System;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.Dapper;

public sealed class OrderDapperRepository
{
    private readonly IDbConnection _connection;

    public OrderDapperRepository(IDbConnection connection) => _connection = connection;

    public async Task<OrderSummaryDto?> GetOrderByIdAsync(
        OrderId orderId,
        CancellationToken ct)
    {
        const string sql = """
            SELECT id, customer_id AS customerId, total_amount AS totalAmount, status
            FROM orders
            WHERE id = @OrderId;
            """;

        var command = new CommandDefinition(sql, new { OrderId = orderId }, cancellationToken: ct);
        return await _connection.QuerySingleOrDefaultAsync<OrderSummaryDto>(command);
    }
}

public sealed record OrderSummaryDto(Guid Id, Guid CustomerId, decimal TotalAmount, string Status);
```

### Use Case 5: Compile-Time Persistence Metadata for Zero-Reflection Mapping

Annotate entities with compile-time persistence attributes (`[Table]`, `[Column]`, `[TenantScoped]`, `[Audit]`) to enable zero-reflection Native AOT metadata lookup per ADR-037:

```csharp
using System;
using System.Linq;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.Persistence;
using EricksonLopez.SharedKernel.Persistence.Generated;

// Zero-reflection lookup via compile-time MetadataSourceGenerator:
EntityMetadata metadata = GeneratedMetadataRegistry
    .GetAllRawMetadata()
    .Single(m => m.ClrType == typeof(OrderEntity));
Console.WriteLine($"Table: {metadata.Schema}.{metadata.TableName}, Primary Key: {metadata.PrimaryKeys[0].ColumnName}");

[Table("orders", Schema = "sales")]
[TenantScoped]
public sealed class OrderEntity : Entity<OrderId>
{
    [Column("order_id", IsPrimaryKey = true)]
    public new OrderId Id => base.Id;

    [Column("customer_id")]
    public CustomerId CustomerId { get; set; }

    [Column("total_amount")]
    public decimal TotalAmount { get; set; }

    [Audit(AuditFieldType.CreatedAt)]
    [Column("created_at")]
    public DateTimeOffset CreatedAt { get; set; }

    public OrderEntity(OrderId id) : base(id) { }
}
```

### Use Case 6: Distributed OpenTelemetry Activity Tracing & Metrics

Wrap event dispatchers with OpenTelemetry for distributed W3C trace propagation and telemetry metrics:

```csharp
using Microsoft.Extensions.DependencyInjection;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.OpenTelemetry;

// Program.cs setup:
services.AddSingleton<IDomainEventDispatcher>(sp =>
{
    var concreteDispatcher = new InMemoryDomainEventDispatcher();
    return new OpenTelemetryDomainEventDispatcher(concreteDispatcher);
});
```

---

## 🔌 Configuration & Integrations

### Entity Framework Core Configuration

Register the `DomainEventsInterceptor` and configure value converters in your `DbContext`:

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using EricksonLopez.SharedKernel.EntityFrameworkCore;

// 1. Dependency Injection setup:
services.AddSharedKernelDomainEventsInterceptor();
// Or register a concrete IDomainEventDispatcher together with DomainEventsInterceptor:
// services.AddSharedKernelDomainEventsInterceptor<MyDomainEventDispatcher>();

services.AddDbContext<ApplicationDbContext>((sp, options) =>
{
    options.UseNpgsql(connectionString)
           .AddInterceptors(sp.GetRequiredService<DomainEventsInterceptor>());
});

// 2. DbContext Conventions:
public class ApplicationDbContext : DbContext
{
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder
            .ConfigureStrongId<OrderId, Guid>()
            .ConfigureStrongId<CustomerId, Guid>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.IgnoreDomainEvents();
    }
}
```

### Dapper Type Handlers & Source Generation

Enable zero-reflection Native AOT Dapper handlers at compile time:

```csharp
using EricksonLopez.SharedKernel.Dapper;

// Option A: Explicit Registration (AOT Safe)
DapperStrongIdRegistry.Register<OrderId, Guid>();
DapperStrongIdRegistry.Register<CustomerId, Guid>();

// Option B: Roslyn Compile-Time Code Generation (AOT Safe)
[assembly: GenerateDapperStrongIdRegistrations]

// Call generated registration at startup:
GeneratedDapperStrongIdRegistryExtensions.RegisterAllGeneratedStrongIds();
```

### Compile-Time Persistence Metadata & Source Generation

Define metadata mappings with explicit attributes to eliminate runtime reflection in infrastructure queries:

```csharp
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.Persistence;

[Table("customers", Schema = "identity")]
[TenantScoped]
public class CustomerEntity : Entity<CustomerId>
{
    [Column("customer_id", IsPrimaryKey = true)]
    public new CustomerId Id => base.Id;

    [Column("email")]
    public string Email { get; set; } = string.Empty;

    [Audit(AuditFieldType.CreatedAt)]
    [Column("created_at")]
    public DateTimeOffset CreatedAt { get; set; }

    public CustomerEntity(CustomerId id) : base(id) { }
}
```

### System.Text.Json Serialization

Strip redundant legacy `EventId` / `OccurredOn` aliases on `DomainEvent` payloads in AOT-safe source-generated contexts via `SharedKernelJsonModifiers`, or register `StrongIdJsonConverterFactory` in non-AOT environments:

```csharp
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using EricksonLopez.SharedKernel.Json;

// 1. Native AOT-safe modifier (attach to JsonSerializerContext or DefaultJsonTypeInfoResolver):
var aotResolver = new DefaultJsonTypeInfoResolver
{
    Modifiers = { SharedKernelJsonModifiers.IgnoreLegacyDomainEventAliases }
};

// 2. Dynamic converter factory for IStrongId<,> (non-AOT / reflection-enabled environments):
var options = new JsonSerializerOptions();
options.Converters.Add(new StrongIdJsonConverterFactory());

var orderId = OrderId.Create();
string json = JsonSerializer.Serialize(orderId, options);
```

### OpenTelemetry Tracing & Metrics

Integrate domain event tracing and BCL metrics into the OpenTelemetry SDK pipeline:

```csharp
using OpenTelemetry.Trace;
using OpenTelemetry.Metrics;
using EricksonLopez.SharedKernel.OpenTelemetry;

builder.Services.AddOpenTelemetry()
    .WithTracing(tracing =>
    {
        tracing.AddSharedKernelInstrumentation()
               .AddAspNetCoreInstrumentation()
               .AddOtlpExporter();
    })
    .WithMetrics(metrics =>
    {
        metrics.AddSharedKernelInstrumentation()
               .AddHttpClientInstrumentation()
               .AddOtlpExporter();
    });
```

### Roslyn Incremental Source Generators

The `EricksonLopez.SharedKernel.SourceGenerators` package provides compile-time code generation for Native AOT:

| Generator | Trigger / Mechanism | Generated Output | Target Framework |
|---|---|---|---|
| `DapperRegistrationGenerator` | `[assembly: GenerateDapperStrongIdRegistrations]` | Static `RegisterAllGeneratedStrongIds()` invoking `DapperStrongIdRegistry.Register<TSelf, TValue>()` for all discovered `IStrongId` types | `netstandard2.0` |
| `MetadataSourceGenerator` | Automatic discovery of `Entity` / `AggregateRoot` / `IEntity` / `IAggregateRoot` classes in assemblies referencing `.Persistence` | Static `GeneratedMetadataRegistry.GetAllRawMetadata()` with `[Table]`/`[Column]`/`[Audit]`/`[TenantScoped]` schema & accessor delegates | `netstandard2.0` |

---

## 🧪 Testing & Quality

### Domain Event Assertions & Collector

`EricksonLopez.SharedKernel.Testing` provides a test spy and fluent assertions for validating domain event emission without mocking frameworks:

```csharp
using System.Linq;
using Xunit;
using EricksonLopez.SharedKernel.Testing;

public class OrderTests
{
    [Fact]
    public void Place_ValidOrder_EmitsOrderPlacedEvent()
    {
        // Arrange
        var orderId = OrderId.Create();
        var customerId = CustomerId.Create();

        // Act
        var order = Order.Place(orderId, customerId, 150.00m);

        // Assert using test extension helper:
        var collector = order.CollectEvents();

        var placedEvent = collector.ExpectEvent<OrderPlacedEvent>(e => e.OrderId == orderId);
        Assert.Equal(customerId, placedEvent.CustomerId);
        Assert.Equal(150.00m, placedEvent.TotalAmount);
    }

    [Fact]
    public void CollectFrom_MultipleAggregates_AggregatesAllEvents()
    {
        var order1 = Order.Place(OrderId.Create(), CustomerId.Create(), 100m);
        var order2 = Order.Place(OrderId.Create(), CustomerId.Create(), 200m);

        var collector = new DomainEventCollector()
            .CollectFrom(order1)
            .CollectFrom(order2);

        Assert.Equal(2, collector.CollectedEvents.Count);
        Assert.Equal(2, collector.OfType<OrderPlacedEvent>().Count());
    }
}
```

### Asynchronous Testing Safety

When verifying asynchronous interceptors and dispatchers, `DomainEventsInterceptor.SavingChangesAsync` guarantees deadlock-free asynchronous execution across all modern test runners (xUnit, NUnit, MSTest).

### Mutation Testing & Quality Gates

The solution enforces a strict Stryker.NET mutation testing policy (`high: 100`, `low: 98`, `break: 95`) across all 8 `src/` packages (`stryker*-config.json`), validated before release by `scripts/verify-mutation-gate.js`. See [Mutation Score Report](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/mutation-score.md) for the complete 8-package profile matrix.

---

## ⚡ Performance Benchmarks

> **Environment:** `.NET 10.0` (`.NET 10.0.10` / `.NET 10.0.14`), `AMD Ryzen 7 9800X3D 4.70GHz`, `X64 RyuJIT x86-64-v4`, `BenchmarkDotNet v0.15.8` (`ShortRun`). See [`docs/performance.md`](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/docs/performance.md) for complete tables.

### Primary Operations Benchmark

| Method | Mean | Error | StdDev | Gen0 | Allocated |
|---|---:|---:|---:|:---:|---:|
| `EntityEquality_SameId` | **0.4191 ns** | 0.3230 ns | 0.0177 ns | - | **0 B** |
| `EntityEquality_DifferentId` | **0.4404 ns** | 0.3043 ns | 0.0167 ns | - | **0 B** |
| `EntityGetHashCode` | **4.2015 ns** | 1.7085 ns | 0.0936 ns | - | **0 B** |
| `AggregateDrainDomainEvents_NoEvents` | **4.3552 ns** | 0.7671 ns | 0.0420 ns | - | **0 B** |
| `AggregateRaiseDomainEvent_FirstTime` *(incl. `new BenchmarkAggregate`)* | **12.1541 ns** | 2.8647 ns | 0.1570 ns | 0.0027 | **136 B** |
| `AggregateRaiseDomainEvent_Subsequent` *(incl. `new BenchmarkAggregate`)* | **18.0480 ns** | 5.7717 ns | 0.3164 ns | 0.0027 | **136 B** |
| `AggregateDrainDomainEvents_WithEvents` *(incl. `new BenchmarkAggregate`)* | **25.8235 ns** | 3.4662 ns | 0.1900 ns | 0.0038 | **192 B** |

### Competitive Parity Benchmark (vs Ardalis.SharedKernel)

Measured against a simulated eager-list baseline (`ArdalisSimulatedAggregateRoot` allocating `new List<ArdalisSimulatedDomainEvent>()` in its constructor):

| Method | Mean | Gen0 | Allocated | Allocation Advantage |
|---|---:|---:|---:|:---:|
| `Ardalis_AggregateHydration_ZeroEvents` *(baseline)* | 5.329 ns | 0.0014 | 72 B | 1.00x |
| `EricksonLopez_AggregateHydration_ZeroEvents` | **2.055 ns** | 0.0008 | **40 B** *(0 B event buffer)* | **0.56x** (`0 B` event list) |
| `Ardalis_DrainEvents_WithEvents` | 37.541 ns | 0.0039 | 200 B | 2.78x |
| `EricksonLopez_DrainEvents_WithEvents` | **11.376 ns** | 0.0022 | **112 B** | **1.56x** |

---

## 🌐 Compatibility & Technical Matrix

### Target Frameworks & Native AOT Support

| Package | Target Framework | Native AOT | Trimmable | Notes |
|---|:---:|:---:|:---:|---|
| `EricksonLopez.SharedKernel` | `net10.0` | ✅ | ✅ | BCL + Tier-0 `EricksonLopez.Events.Contracts 3.0.0` |
| `EricksonLopez.SharedKernel.EntityFrameworkCore` | `net10.0` | ⚠️ | ⚠️ | AOT-safe with `ConfigureStrongId<,>()`; `ConfigureStrongIdsFromAssembly*` require dynamic code |
| `EricksonLopez.SharedKernel.Dapper` | `net10.0` | ⚠️ | ⚠️ | AOT-safe with `Register<,>()`, `EntityIdTypeHandler<TId>`, `DapperBclTypeHandlerRegistry.RegisterAll()`, or SourceGen |
| `EricksonLopez.SharedKernel.Persistence` | `net10.0` | ✅ | ✅ | Zero-reflection `EntityMetadata` & attributes |
| `EricksonLopez.SharedKernel.Json` | `net10.0` | ✅ | ✅ | `IsAotCompatible=true` (`SharedKernelJsonModifiers` is AOT-safe; `StrongIdJsonConverter*` carry `[RequiresDynamicCode]`/`[RequiresUnreferencedCode]`) |
| `EricksonLopez.SharedKernel.SourceGenerators` | `netstandard2.0` | ✅ | ✅ | Roslyn incremental source generator (`netstandard2.0`) |
| `EricksonLopez.SharedKernel.OpenTelemetry` | `net10.0` | ✅ | ✅ | BCL `ActivitySource` & `Meter` |
| `EricksonLopez.SharedKernel.Testing` | `net10.0` | ✅ | ✅ | Test doubles & assertion extensions |

### Reflection-Free AOT API Alternatives

| Package | Reflection-Requiring API (Non-AOT) | AOT-Safe Alternative |
|---|---|---|
| **Dapper** | `DapperStrongIdRegistry.RegisterFromAssembly(...)` / `RegisterByConvention(...)` | `DapperStrongIdRegistry.Register<TSelf, TValue>()`, `EntityIdTypeHandler<TId>`, or `[assembly: GenerateDapperStrongIdRegistrations]` |
| **EF Core** | `ModelConfigurationBuilder.ConfigureStrongIdsFromAssembly(...)` | `ModelConfigurationBuilder.ConfigureStrongId<TId, TValue>()` |
| **Persistence** | Runtime reflection property scanning | Compile-time `MetadataSourceGenerator` + `GeneratedMetadataRegistry.GetAllRawMetadata()` |
| **JSON** | `StrongIdJsonConverterFactory`, `StrongIdJsonConverter<TSelf, TValue>` (`[RequiresDynamicCode]` / `[RequiresUnreferencedCode]`) | `SharedKernelJsonModifiers.IgnoreLegacyDomainEventAliases` with `System.Text.Json` `JsonSerializerContext` source generation |

---

> **Target Framework & Lifecycle Policy**: Pure `.NET 10` (`net10.0` Modern LTS) runtime floor with zero legacy polyfills and Native AOT & trimming support (`Full` AOT across Core, `.Persistence`, `.Json` [with `SharedKernelJsonModifiers` AOT-safe and `StrongIdJsonConverter*` explicitly annotated `[RequiresDynamicCode]`/`[RequiresUnreferencedCode]`], `.OpenTelemetry`, and `.Testing`; `Partial` AOT `EX-AOT-PARTIAL` exemptions for `.Dapper` and `.EntityFrameworkCore` due to reflection-based assembly/convention scanners and third-party micro-ORM/ORM runtime paths) — alongside `.NET Standard 2.0` (`netstandard2.0`) exclusively for Roslyn incremental source generators.

## 🏛️ Architecture & Design Principles

### Clean Architecture Boundary Flow

`EricksonLopez.SharedKernel` forms the innermost sovereign Tier-0 substrate of the Clean Architecture dependency graph:

```mermaid
flowchart TD
    subgraph Presentation ["Presentation Layer"]
        API["Minimal APIs / Controllers"]
    end

    subgraph Application ["Application Layer"]
        Handlers["Command / Query Handlers"]
        Ports["Consumer Ports & IDomainEventDispatcher"]
    end

    subgraph Domain ["Domain Layer"]
        Entities["Entities & Aggregates"]
        Events["Domain Events"]
        IDs["Strongly-Typed IDs"]
    end

    subgraph Infrastructure ["Infrastructure Layer"]
        EF["EF Core Interceptor & DbContext"]
        DapperRepo["Dapper Strongly-Typed ID Repositories"]
        OTel["OpenTelemetry Event Dispatcher"]
    end

    subgraph Tier0 ["Tier-0 Foundation Substrate"]
        SK["EricksonLopez.SharedKernel (Entity, AggregateRoot, DomainEvent, OperationTimeContext)"]
    end

    API --> Application
    Handlers --> Domain
    Ports --> Domain
    Entities --> SK
    Events --> SK
    IDs --> SK
    Infrastructure --> Application
    Infrastructure --> SK
```

### Aggregate Lifecycle & Lazy Domain Event Buffer

Aggregate roots maintain a lazy internal buffer to eliminate GC allocations during read-only entity hydration:

```mermaid
stateDiagram-v2
    [*] --> Instantiated: "Hydrated from Database or Constructor"
    Instantiated --> EventRecorded: "RaiseDomainEvent(DomainEvent)"
    EventRecorded --> EventRecorded: "RaiseDomainEvent(DomainEvent)"
    EventRecorded --> Drained: "DrainDomainEvents()"
    Instantiated --> Drained: "DrainDomainEvents() returns Empty"
    Drained --> [*]
```

### Core Invariants & Sovereign Boundaries

1. **Zero Third-Party Dependencies:** Core `EricksonLopez.SharedKernel` references only .NET BCL types and Tier-0 `EricksonLopez.Events.Contracts` (`3.0.0`).
2. **Immutable Entity Identity:** `Entity<TId>.Id` is `public TId Id { get; protected init; }` in `v5.0.0` and should be initialized via `base(id)` (`v6.0.0` will enforce constructor-only immutability per ADR-013).
3. **Atomic Event Draining:** `DrainDomainEvents()` atomically detaches and snapshots pending events; `DomainEvents` provides a non-destructive snapshot, `ClearDomainEvents()` discards pending events, and `RequeueDomainEvents()` restores events on rollback.
4. **Native AOT Discipline:** Production builds enforce `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`, `<EnableTrimAnalyzer>true</EnableTrimAnalyzer>`, and `<EnableAotAnalyzer>true</EnableAotAnalyzer>`.

---

## 🛡️ Best Practices & Anti-Patterns

| Scenario | ❌ Avoid | ✅ Recommended |
|---|---|---|
| **Identity Modeling** | Using raw `Guid` or `long` primitives for entity keys | Implementing `IStrongId<TSelf, TValue>` via `readonly record struct` |
| **Aggregate Instantiation** | Initializing `List<IDomainEvent>` in entity constructors | Relying on built-in lazy buffer in `AggregateRoot<TId>` |
| **Event Extraction** | Exposing mutable `List<IDomainEvent>` properties on aggregates | Invoking `aggregate.DrainDomainEvents()` atomically |
| **EF Core Model Config** | Allowing EF Core to map custom domain event properties | Using `modelBuilder.IgnoreDomainEvents()` convention |
| **EF Core Interception** | Invoking synchronous `SaveChanges()` with async dispatchers | Using `SaveChangesAsync()` with `DomainEventsInterceptor.SavingChangesAsync` |
| **Dapper Registration** | Calling `RegisterFromAssembly` in Native AOT deployments | Using explicit `Register<,>()` or `[assembly: GenerateDapperStrongIdRegistrations]` |
| **Dapper Mapping** | Using raw primitive SQL parameters and manual mapping | Registering Dapper type handlers via `EricksonLopez.SharedKernel.Dapper` |
| **Persistence Metadata** | Scanning reflection attributes at runtime | Querying `GeneratedMetadataRegistry.GetAllRawMetadata()` generated at compile time |
| **Domain Logic Purity** | Referencing `DbContext`, HTTP abstractions, or ORMs in entities | Keeping entities 100% pure and dependent only on Tier-0 abstractions |

---

## ⚠️ Troubleshooting & Common Pitfalls

> [!CAUTION]
> Review the common failure modes and diagnostic resolutions below to avoid runtime exceptions or compilation errors.

### 1. `System.ArgumentException: Entity identity cannot be default.`

- **Symptom:** Exception thrown when instantiating `Entity<TId>(id)` or `AggregateRoot<TId>(id)`.
- **Root Cause:** `Entity<TId>(TId id)` enforces non-default identities upon construction (and rejects whitespace or `'\0'` for `Entity<string>`). Passing `Guid.Empty`, `0`, `null`, or an uninitialized struct triggers this guard.
- **Resolution:** Ensure a valid, non-default identifier is provided before instantiation (e.g. `OrderId.Create()`).

### 2. `CS0200` / `CS8852`: Cannot assign `Entity<TId>.Id` externally

- **Symptom:** Compiler error when attempting to assign `entity.Id = newId;` after construction.
- **Root Cause:** `Id` uses `{ get; protected init; }`, preventing external mutation after construction.
- **Resolution:** Pass the identifier via constructor to `base(id)`.

### 3. Synchronous `SaveChanges()` and `NotSupportedException` (ADR-031)

- **Symptom:** `NotSupportedException` thrown when calling synchronous `DbContext.SaveChanges()` with a custom `IDomainEventDispatcher`.
- **Root Cause:** `DomainEventsInterceptor.SavingChanges` / `SavedChanges` invokes `IDomainEventDispatcher.Dispatch(events)` synchronously rather than blocking on `DispatchAsync`. The default interface method on `IDomainEventDispatcher.Dispatch` throws `NotSupportedException` (`BC-017`) to prevent sync-over-async deadlocks.
- **Resolution:** Always prefer `await dbContext.SaveChangesAsync(cancellationToken)`, or explicitly implement `void Dispatch(IReadOnlyList<IDomainEvent>)` on synchronous dispatchers.

### 4. Native AOT Warnings `IL2026` / `IL3050` During Publish

- **Symptom:** Trimming and dynamic code warnings emitted during `dotnet publish -c Release -r linux-x64`.
- **Root Cause:** Calling reflection-based scanning methods (`RegisterFromAssembly`, `RegisterByConvention`, `ConfigureStrongIdsFromAssembly`, or `StrongIdJsonConverter*`).
- **Resolution:** Switch to compile-time source generation (`[assembly: GenerateDapperStrongIdRegistrations]`) or explicit registration (`DapperStrongIdRegistry.Register<OrderId, Guid>()`, `ConfigureStrongId<OrderId, Guid>()`).

### 5. EF Core Mapping Domain Events as Columns

- **Symptom:** EF Core migration attempts to map `DomainEvents` or custom event properties.
- **Root Cause:** Model conventions need `modelBuilder.IgnoreDomainEvents()` in `OnModelCreating`.
- **Resolution:** Call `modelBuilder.IgnoreDomainEvents()` in `OnModelCreating`, which ignores both `DomainEvents` and `DrainDomainEvents` across all `IHasDomainEvents` entities.

---

## 🌐 Part of the EricksonLopez Ecosystem

Explore the modular [EricksonLopez .NET Ecosystem](https://ericksonlopez.dev) for modern .NET enterprise architectures:

- ⚡ [**EricksonLopez.Result**](https://github.com/ericksonlopezf/dotnet-result) — High-Performance Struct-Based Result Pattern, Telemetry & Railway-Oriented Programming.
- 🧱 [**EricksonLopez.DomainPrimitives**](https://github.com/ericksonlopezf/dotnet-domain-primitives) — Zero-Allocation Domain Primitives, SmartEnums & Value Object Rules.
- 🏛️ **EricksonLopez.SharedKernel** — Foundational Tier-0 DDD entities, aggregate roots, lazy domain events & Clean Architecture contracts.
- 💎 [**EricksonLopez.ValueObjects**](https://github.com/ericksonlopezf/dotnet-value-objects) — Immutable financial and domain Value Objects with multi-country fiscal satellites.
- 🔍 [**EricksonLopez.Specification**](https://github.com/ericksonlopezf/dotnet-specification) — Composable, AOT-First Specification Pattern and Query Evaluators.
- 📬 [**EricksonLopez.Events**](https://github.com/ericksonlopezf/dotnet-events) — Enterprise Integration Event Contracts, CloudEvents & Distributed Messaging Envelopes.
- 🔄 [**EricksonLopez.Mediator**](https://github.com/ericksonlopezf/dotnet-mediator) — Zero-Allocation In-Process Mediator and Pipeline Behaviors.
- 📦 [**EricksonLopez.Outbox**](https://github.com/ericksonlopezf/dotnet-outbox) — Transactional Outbox Pattern & Resilient Background Message Dispatching.

---

## 🤝 Contributing

Contributions are welcome! Please follow these steps to build and test locally:

### 1. Prerequisites

- [.NET 10.0 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- Git

### 2. Build the Solution

```bash
git clone https://github.com/ericksonlopezf/dotnet-shared-kernel.git
cd dotnet-shared-kernel
dotnet build EricksonLopez.SharedKernel.slnx --configuration Release
```

### 3. Run Automated Tests

```bash
dotnet test EricksonLopez.SharedKernel.slnx --configuration Release --no-build
```

### 4. Run Mutation Testing

```bash
dotnet stryker -c stryker-config.json
```

For full contribution guidelines, please read [CONTRIBUTING.md](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/CONTRIBUTING.md) and [CODE_OF_CONDUCT.md](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/CODE_OF_CONDUCT.md).

### 💬 Support & Community

- **Support Guide**: [SUPPORT.md](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/SUPPORT.md)
- **Questions & Discussions**: [GitHub Discussions](https://github.com/ericksonlopezf/dotnet-shared-kernel/discussions)
- **Bug Reports & Issues**: [GitHub Issues](https://github.com/ericksonlopezf/dotnet-shared-kernel/issues)
- **Security Inquiries**: [Security Policy](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/SECURITY.md) or direct email to [ericksonlopezf@gmail.com](mailto:ericksonlopezf@gmail.com)
- **Direct Support & Inquiries**: [ericksonlopezf@gmail.com](mailto:ericksonlopezf@gmail.com)

---

## 📄 License

Distributed under the [MIT License](https://github.com/ericksonlopezf/dotnet-shared-kernel/blob/main/LICENSE). Copyright © 2026 Erickson Lopez.
