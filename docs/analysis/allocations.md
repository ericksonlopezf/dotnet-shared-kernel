# Allocation & Memory Profile Analysis (`v5.0.0`)

This document details the memory footprint and allocation invariants of `EricksonLopez.SharedKernel`.

---

## 1. Zero-Allocation Domain Invariants

| Operation | Traditional DDD Framework | `EricksonLopez.SharedKernel` | Improvement |
|---|---|---|---|
| **Entity ID Representation** | Heap `class` wrapper or boxed `Guid` | **0 B** (`readonly record struct` implementing `IEntityId<TSelf>` or `IStrongId<,>`) | **Zero Heap Allocation** |
| **Domain Event Collection (Read Path)** | Eager `List<IDomainEvent>` in ctor | **0 B** (Lazy `_domainEvents` remains `null` until `RaiseDomainEvent`) | **Zero Alloc on Read-Only Hydration** |
| **Empty `DrainDomainEvents()`** | New wrapper or copy | **0 B** (`ReadOnlyDomainEventList.Empty`) | **Zero Heap Allocation** |
| **Dapper Strong-ID Mapping** | Reflection `Activator` per query | **0 B** (`StrongIdTypeHandler<,>` / `EntityIdTypeHandler<TId>` registered at startup) | **Zero Steady-State Reflection** |
