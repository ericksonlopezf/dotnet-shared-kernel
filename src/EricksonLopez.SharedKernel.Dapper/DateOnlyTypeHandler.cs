// Copyright © Erickson Lopez. MIT License.
using System;
using System.Data;
using System.Globalization;
using Dapper;

namespace EricksonLopez.SharedKernel.Dapper;

/// <summary>
/// Provides a Dapper <see cref="SqlMapper.TypeHandler{T}"/> for mapping <see cref="DateOnly"/> values to and from database parameters.
/// </summary>
public sealed class DateOnlyTypeHandler : SqlMapper.TypeHandler<DateOnly>
{
    /// <summary>
    /// Converts a database value into a <see cref="DateOnly"/> instance.
    /// </summary>
    /// <param name="value">The raw database value (<see cref="DateOnly"/>, <see cref="DateTime"/>, invariant string, or convertible value).</param>
    /// <returns>The parsed <see cref="DateOnly"/> value.</returns>
    /// <exception cref="DataException"><paramref name="value"/> is <see langword="null"/> or <see cref="DBNull"/>.</exception>
    /// <exception cref="FormatException"><paramref name="value"/> cannot be parsed as a valid date.</exception>
    /// <exception cref="InvalidCastException"><paramref name="value"/> cannot be converted to <see cref="DateTime"/>.</exception>
    public override DateOnly Parse(object value) =>
        value switch
        {
            null or DBNull => throw new DataException("Cannot map null database value to non-nullable DateOnly."),
            DateOnly dateOnly => dateOnly,
            DateTime dateTime => DateOnly.FromDateTime(dateTime),
            string str when DateOnly.TryParse(str, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed) => parsed,
            _ => DateOnly.FromDateTime(Convert.ToDateTime(value, CultureInfo.InvariantCulture))
        };

    /// <summary>
    /// Assigns a <see cref="DateOnly"/> value to a database parameter with <see cref="DbType.Date"/>.
    /// </summary>
    /// <param name="parameter">The database parameter to configure.</param>
    /// <param name="value">The <see cref="DateOnly"/> value to assign.</param>
    /// <exception cref="ArgumentNullException"><paramref name="parameter"/> is <see langword="null"/>.</exception>
    public override void SetValue(IDbDataParameter parameter, DateOnly value)
    {
        ArgumentNullException.ThrowIfNull(parameter);
        parameter.DbType = DbType.Date;
        parameter.Value = value.ToDateTime(TimeOnly.MinValue);
    }
}
