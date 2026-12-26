// Copyright © Erickson Lopez. MIT License.

namespace EricksonLopez.SharedKernel.Persistence;

using System;

/// <summary>
/// Marks an entity class or struct as tenant-scoped for compile-time persistence metadata extraction and tenant isolation.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
public sealed class TenantScopedAttribute : Attribute
{
}
