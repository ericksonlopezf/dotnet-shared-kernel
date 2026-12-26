// Copyright © Erickson Lopez. MIT License.
using System;
using Dapper;

namespace EricksonLopez.SharedKernel.Dapper;

/// <summary>
/// Provides static registration methods for standard BCL Dapper TypeHandlers.
/// </summary>
public static class DapperBclTypeHandlerRegistry
{
    private static readonly DateOnlyTypeHandler _dateOnlyHandler = new();
    private static readonly DateTimeOffsetTypeHandler _dateTimeOffsetHandler = new();
    private static readonly TimeOnlyTypeHandler _timeOnlyHandler = new();

    /// <summary>
    /// Registers all standard BCL type handlers (<see cref="DateOnly"/>, <see cref="DateTimeOffset"/>, <see cref="TimeOnly"/>) with Dapper.
    /// </summary>
    /// <remarks>
    /// The underlying BCL type handlers (<see cref="DateOnlyTypeHandler"/>, <see cref="DateTimeOffsetTypeHandler"/>,
    /// and <see cref="TimeOnlyTypeHandler"/>) are zero-reflection and AOT-safe; however, <c>Dapper 2.1.86</c>'s
    /// <c>SqlMapper.AddTypeHandler</c> instantiates <c>TypeHandlerCache&lt;&gt;</c> via <c>MakeGenericType</c> at runtime
    /// unless paired with <c>Dapper.AOT</c> or guarded with <c>RuntimeFeature.IsDynamicCodeSupported</c>.
    /// </remarks>
    public static void RegisterAll()
    {
        SqlMapper.AddTypeHandler(_dateOnlyHandler);
        SqlMapper.AddTypeHandler(_dateTimeOffsetHandler);
        SqlMapper.AddTypeHandler(_timeOnlyHandler);
    }
}
