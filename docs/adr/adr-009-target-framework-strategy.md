# ADR-009: Target Framework Strategy

## Status
Accepted

## Date
2026-09-04

## Context
The `EricksonLopez.SharedKernel` library must balance the adoption of modern C# features, AOT constraints, and compatibility with consumer projects.

## Decision
All runtime, adapter, test, and benchmark projects target `.NET 10 LTS` (`net10.0`) exclusively, while `EricksonLopez.SharedKernel.SourceGenerators` targets `netstandard2.0` as required by the Roslyn compiler host.

Consolidating on `.NET 10 LTS` (`net10.0`, C# 14.0, `AnalysisLevel=10.0-recommended`) eliminates multi-TFM preprocessor conditionals, enables first-class `.NET 10` BCL primitives (`System.Threading.Lock`, `Guid.CreateVersion7()`), and guarantees uniform Native AOT (`IsAotCompatible=true`) and trimming (`IsTrimmable=true`) verification across every shipping runtime package.

## Consequences
- **Positive:** Uniform Native AOT and trimming guarantees, zero legacy TFM `#if` branching, and direct access to `.NET 10 LTS` runtime primitives.
- **Negative:** Consuming applications must target `net10.0` or newer to upgrade to `v5.0.0`.
