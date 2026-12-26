// Copyright © Erickson Lopez. MIT License.
using System;
using System.Data;
using System.Globalization;
using Dapper;

namespace EricksonLopez.SharedKernel.Dapper;

/// <summary>
/// Provides a Dapper <see cref="SqlMapper.TypeHandler{T}"/> for mapping <see cref="DateTimeOffset"/> values to and from database parameters.
/// </summary>
/// <remarks>
/// <see cref="DateTime"/> values and offset-less strings are normalized to UTC during parsing, while explicit <see cref="DateTimeOffset"/> offsets are preserved.
/// </remarks>
public sealed class DateTimeOffsetTypeHandler : SqlMapper.TypeHandler<DateTimeOffset>
{
    /// <summary>
    /// Converts a database value into a <see cref="DateTimeOffset"/> instance.
    /// </summary>
    /// <param name="value">The raw database value (<see cref="DateTimeOffset"/>, <see cref="DateTime"/>, or invariant string representation).</param>
    /// <returns>The parsed <see cref="DateTimeOffset"/> value.</returns>
    /// <exception cref="DataException"><paramref name="value"/> is <see langword="null"/> or <see cref="DBNull"/>.</exception>
    /// <exception cref="FormatException"><paramref name="value"/> cannot be parsed as a valid <see cref="DateTimeOffset"/>.</exception>
    public override DateTimeOffset Parse(object value) =>
        value switch
        {
            null or DBNull => throw new DataException("Cannot map null database value to non-nullable DateTimeOffset."),
            DateTimeOffset dto => dto,
            DateTime dt => dt.Kind switch
            {
                DateTimeKind.Utc => new DateTimeOffset(dt, TimeSpan.Zero),
                DateTimeKind.Local => new DateTimeOffset(dt.ToUniversalTime(), TimeSpan.Zero),
                _ => new DateTimeOffset(DateTime.SpecifyKind(dt, DateTimeKind.Utc), TimeSpan.Zero)
            },
            string str => DateTimeOffset.Parse(str, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal),
            _ => DateTimeOffset.Parse(value.ToString()!, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal)
        };

    /// <summary>
    /// Assigns a <see cref="DateTimeOffset"/> value to a database parameter with <see cref="DbType.DateTimeOffset"/>.
    /// </summary>
    /// <param name="parameter">The database parameter to configure.</param>
    /// <param name="value">The <see cref="DateTimeOffset"/> value to assign.</param>
    /// <exception cref="ArgumentNullException"><paramref name="parameter"/> is <see langword="null"/>.</exception>
    public override void SetValue(IDbDataParameter parameter, DateTimeOffset value)
    {
        ArgumentNullException.ThrowIfNull(parameter);
        parameter.DbType = DbType.DateTimeOffset;
        parameter.Value = value;
    }
}
