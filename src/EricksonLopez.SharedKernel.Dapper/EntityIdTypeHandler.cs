// Copyright © Erickson Lopez. MIT License.
using System;
using System.Data;
using Dapper;

namespace EricksonLopez.SharedKernel.Dapper;

/// <summary>
/// Provides a zero-reflection Dapper <see cref="SqlMapper.TypeHandler{T}"/> for strongly-typed identifiers implementing <see cref="IEntityId{TSelf}"/>.
/// </summary>
/// <typeparam name="TId">The strongly-typed identifier struct type.</typeparam>
public sealed class EntityIdTypeHandler<TId> : SqlMapper.TypeHandler<TId>
    where TId : struct, IEntityId<TId>
{
    /// <summary>
    /// Assigns the underlying <see cref="Guid"/> value of <paramref name="value"/> to the database parameter with <see cref="DbType.Guid"/>.
    /// </summary>
    /// <param name="parameter">The database parameter to configure.</param>
    /// <param name="value">The strongly-typed identifier whose <see cref="Guid"/> value is assigned.</param>
    /// <exception cref="ArgumentNullException"><paramref name="parameter"/> is <see langword="null"/>.</exception>
    public override void SetValue(IDbDataParameter parameter, TId value)
    {
        ArgumentNullException.ThrowIfNull(parameter);
        parameter.Value = value.Value;
        parameter.DbType = DbType.Guid;
    }

    /// <summary>
    /// Converts a raw database value into a <typeparamref name="TId"/> strongly-typed identifier.
    /// </summary>
    /// <param name="value">The raw database value (<see cref="Guid"/>, valid GUID string, or 16-byte <see cref="byte"/> array).</param>
    /// <returns>A <typeparamref name="TId"/> instance created from the parsed <see cref="Guid"/>.</returns>
    /// <exception cref="InvalidCastException"><paramref name="value"/> is <see langword="null"/> or cannot be converted to a <see cref="Guid"/>.</exception>
    public override TId Parse(object value) => value switch
    {
        Guid guid => TId.Create(guid),
        string str when Guid.TryParse(str, out var parsed) => TId.Create(parsed),
        byte[] bytes when bytes.Length == 16 => TId.Create(new Guid(bytes)),
        _ => throw new InvalidCastException($"Cannot convert {value?.GetType().FullName ?? "null"} to {typeof(TId).Name}")
    };
}
