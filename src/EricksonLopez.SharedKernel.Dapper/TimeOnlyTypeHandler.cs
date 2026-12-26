// Copyright © Erickson Lopez. MIT License.
using System;
using System.Data;
using System.Globalization;
using Dapper;

namespace EricksonLopez.SharedKernel.Dapper;

/// <summary>
/// Provides a Dapper <see cref="SqlMapper.TypeHandler{T}"/> for mapping <see cref="TimeOnly"/> values to and from database parameters.
/// </summary>
public sealed class TimeOnlyTypeHandler : SqlMapper.TypeHandler<TimeOnly>
{
    /// <summary>
    /// Converts a database value into a <see cref="TimeOnly"/> instance.
    /// </summary>
    /// <param name="value">The raw database value (<see cref="TimeOnly"/>, <see cref="TimeSpan"/>, <see cref="DateTime"/>, or invariant string).</param>
    /// <returns>The parsed <see cref="TimeOnly"/> value.</returns>
    /// <exception cref="DataException"><paramref name="value"/> is <see langword="null"/> or cannot be converted to <see cref="TimeOnly"/>.</exception>
    public override TimeOnly Parse(object value) =>
        value switch
        {
            TimeOnly timeOnly => timeOnly,
            TimeSpan timeSpan => TimeOnly.FromTimeSpan(timeSpan),
            DateTime dateTime => TimeOnly.FromDateTime(dateTime),
            string str when TimeOnly.TryParse(str, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed) => parsed,
            _ => throw new DataException($"Cannot convert value of type '{value?.GetType().FullName ?? "null"}' to {nameof(TimeOnly)}.")
        };

    /// <summary>
    /// Assigns a <see cref="TimeOnly"/> value to a database parameter as a <see cref="TimeSpan"/> with <see cref="DbType.Time"/>.
    /// </summary>
    /// <param name="parameter">The database parameter to configure.</param>
    /// <param name="value">The <see cref="TimeOnly"/> value to assign.</param>
    /// <exception cref="ArgumentNullException"><paramref name="parameter"/> is <see langword="null"/>.</exception>
    public override void SetValue(IDbDataParameter parameter, TimeOnly value)
    {
        ArgumentNullException.ThrowIfNull(parameter);
        parameter.DbType = DbType.Time;
        parameter.Value = value.ToTimeSpan();
    }
}
