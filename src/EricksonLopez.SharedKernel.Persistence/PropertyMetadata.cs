// Copyright © Erickson Lopez. MIT License.
namespace EricksonLopez.SharedKernel.Persistence;

using System;

using System.Runtime.CompilerServices;

/// <summary>
/// Represents compile-time extracted metadata for a single property of a domain entity.
/// Provides statically typed delegate accessors (Getter and Setter) to eliminate runtime reflection.
/// </summary>
/// <param name="ClrName">The CLR name of the property.</param>
/// <param name="ClrType">The CLR type of the property.</param>
/// <param name="ColumnName">The mapped database column name.</param>
/// <param name="DatabaseType">The database data type descriptor.</param>
/// <param name="IsKey"><see langword="true"/> if this column is part of the primary key; otherwise, <see langword="false"/>.</param>
/// <param name="IsNullable"><see langword="true"/> if this property accepts <see langword="null"/> values; otherwise, <see langword="false"/>.</param>
/// <param name="IsAuditColumn"><see langword="true"/> if this property is decorated with an audit marker; otherwise, <see langword="false"/>.</param>
/// <param name="IsSoftDeleteColumn"><see langword="true"/> if this property manages soft deletion state; otherwise, <see langword="false"/>.</param>
/// <param name="IsTenantColumn"><see langword="true"/> if this property holds the tenant identifier; otherwise, <see langword="false"/>.</param>
/// <param name="IsConcurrencyToken"><see langword="true"/> if this property acts as an optimistic concurrency token; otherwise, <see langword="false"/>.</param>
/// <param name="Getter">Compiled delegate to retrieve the property value without reflection.</param>
/// <param name="Setter">Compiled delegate to set the property value without reflection, or <see langword="null"/> if read-only.</param>
public sealed record PropertyMetadata(
    string ClrName,
    Type ClrType,
    string ColumnName,
    string DatabaseType,
    bool IsKey,
    bool IsNullable,
    bool IsAuditColumn,
    bool IsSoftDeleteColumn,
    bool IsTenantColumn,
    bool IsConcurrencyToken,
    Func<object, object?> Getter,
    Action<object, object?>? Setter)
{
    /// <summary>
    /// Gets the optional strongly typed getter delegate (for example, <c>Func&lt;TEntity, TProperty&gt;</c>).
    /// </summary>
    public Delegate? StronglyTypedGetter { get; init; }

    /// <summary>
    /// Gets the optional strongly typed setter delegate (for example, <c>Action&lt;TEntity, TProperty&gt;</c>).
    /// </summary>
    public Delegate? StronglyTypedSetter { get; init; }

    /// <summary>
    /// Retrieves the property value without boxing allocations when strongly-typed delegate is available.
    /// </summary>
    /// <typeparam name="TEntity">The entity type declaring the property.</typeparam>
    /// <typeparam name="TProperty">The property value type.</typeparam>
    /// <param name="entity">The entity instance from which to read the property value.</param>
    /// <returns>The property value, or <see langword="default"/> when the underlying value is <see langword="null"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TProperty GetValue<TEntity, TProperty>(TEntity entity)
    {
        if (StronglyTypedGetter is Func<TEntity, TProperty> typedGetter)
        {
            return typedGetter(entity);
        }

        var val = Getter(entity!);
        return val is null ? default! : (TProperty)val;
    }

    /// <summary>
    /// Assigns the property value without boxing allocations when strongly-typed delegate is available.
    /// </summary>
    /// <typeparam name="TEntity">The entity type declaring the property.</typeparam>
    /// <typeparam name="TProperty">The property value type.</typeparam>
    /// <param name="entity">The entity instance on which to assign the property value.</param>
    /// <param name="value">The value to assign to the property.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetValue<TEntity, TProperty>(TEntity entity, TProperty value)
    {
        if (StronglyTypedSetter is Action<TEntity, TProperty> typedSetter)
        {
            typedSetter(entity, value);
            return;
        }

        Setter?.Invoke(entity!, value);
    }
}
