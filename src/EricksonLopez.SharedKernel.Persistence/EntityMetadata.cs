// Copyright © Erickson Lopez. MIT License.
namespace EricksonLopez.SharedKernel.Persistence;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

/// <summary>
/// Represents compile-time extracted schema and persistence metadata for a domain entity.
/// Contains pre-computed column indices, primary keys, and specialized structural markers (tenant, audit, concurrency).
/// </summary>
public sealed record EntityMetadata
{
    private readonly IReadOnlyList<PropertyMetadata> _columns = Array.Empty<PropertyMetadata>();
    private readonly IReadOnlyList<PropertyMetadata> _primaryKeys = Array.Empty<PropertyMetadata>();

    /// <summary>
    /// Gets the CLR type of the domain entity.
    /// </summary>
    public required Type ClrType { get; init; }

    /// <summary>
    /// Gets the target database table name.
    /// </summary>
    public string TableName { get; init; } = string.Empty;

    /// <summary>
    /// Gets the database schema name.
    /// </summary>
    /// <value>The database schema name. The default value is <c>"public"</c>.</value>
    public string Schema { get; init; } = "public";

    /// <summary>
    /// Gets the complete list of mapped columns for this entity.
    /// </summary>
    public IReadOnlyList<PropertyMetadata> Columns
    {
        get => _columns;
        init => _columns = Snapshot(value);
    }

    /// <summary>
    /// Gets the list of primary key columns for this entity.
    /// </summary>
    public IReadOnlyList<PropertyMetadata> PrimaryKeys
    {
        get => _primaryKeys;
        init => _primaryKeys = Snapshot(value);
    }

    /// <summary>
    /// Gets the tenant column metadata, or <see langword="null"/> if the entity is not tenant-scoped.
    /// </summary>
    public PropertyMetadata? TenantColumn { get; init; }

    /// <summary>
    /// Gets the soft delete column metadata, or <see langword="null"/> if soft deletion is not enabled.
    /// </summary>
    public PropertyMetadata? SoftDeleteColumn { get; init; }

    /// <summary>
    /// Gets the concurrency token column metadata, or <see langword="null"/> if optimistic concurrency is not configured.
    /// </summary>
    public PropertyMetadata? ConcurrencyToken { get; init; }

    private Dictionary<string, PropertyMetadata>? _columnIndex;

    // Dedicated lock object required by the thread-safe EnsureInitialized overload.
    // The single-argument overload allows duplicate factory invocations under concurrent access.
    private object? _columnIndexLock;

    private Dictionary<string, PropertyMetadata> ColumnIndex =>
        LazyInitializer.EnsureInitialized(ref _columnIndex, ref _columnIndexLock, () =>
        {
            var dict = new Dictionary<string, PropertyMetadata>(Columns.Count, StringComparer.Ordinal);
            foreach (var col in Columns)
            {
                dict[col.ClrName] = col;
            }
            return dict;
        });


    /// <summary>
    /// Retrieves the property metadata for the given CLR property name.
    /// </summary>
    /// <param name="clrName">The name of the CLR property.</param>
    /// <returns>The associated <see cref="PropertyMetadata"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="clrName"/> is <see langword="null"/>.</exception>
    /// <exception cref="KeyNotFoundException">No column matches <paramref name="clrName"/>.</exception>
    public PropertyMetadata GetColumn(string clrName)
    {
        ArgumentNullException.ThrowIfNull(clrName);
        if (ColumnIndex.TryGetValue(clrName, out var meta))
            return meta;
        throw new KeyNotFoundException($"Column '{clrName}' not found on entity '{ClrType.Name}'.");
    }

    /// <summary>
    /// Attempts to retrieve the property metadata for the given CLR property name.
    /// </summary>
    /// <param name="clrName">The name of the CLR property.</param>
    /// <param name="meta">When this method returns, contains the metadata if found; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if the column metadata was found; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="clrName"/> is <see langword="null"/>.</exception>
    public bool TryGetColumn(string clrName, out PropertyMetadata? meta)
    {
        ArgumentNullException.ThrowIfNull(clrName);
        return ColumnIndex.TryGetValue(clrName, out meta);
    }

    private static IReadOnlyList<PropertyMetadata> Snapshot(IReadOnlyList<PropertyMetadata>? source)
    {
        if (source is null || source.Count == 0)
        {
            return Array.Empty<PropertyMetadata>();
        }

        if (source is SnapshotReadOnlyList existing)
        {
            return existing;
        }

        return new SnapshotReadOnlyList(source.ToArray());
    }

    private sealed class SnapshotReadOnlyList : IReadOnlyList<PropertyMetadata>
    {
        private readonly PropertyMetadata[] _items;

        public SnapshotReadOnlyList(PropertyMetadata[] items) => _items = items;

        public PropertyMetadata this[int index] => _items[index];

        public int Count => _items.Length;

        public IEnumerator<PropertyMetadata> GetEnumerator() => ((IEnumerable<PropertyMetadata>)_items).GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => _items.GetEnumerator();
    }
}
