// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Reflection;
using Dapper;

namespace EricksonLopez.SharedKernel.Dapper.Tests.Fakes;

internal static class DapperTestHandlerLookup
{
    private static readonly FieldInfo _typeHandlersField = typeof(SqlMapper).GetField(
        "typeHandlers",
        BindingFlags.Static | BindingFlags.NonPublic)!;

    public static SqlMapper.ITypeHandler? GetRegisteredHandler(Type type)
    {
        if (!SqlMapper.HasTypeHandler(type))
        {
            return null;
        }

        if (_typeHandlersField.GetValue(null) is Dictionary<Type, SqlMapper.ITypeHandler> handlers &&
            handlers.TryGetValue(type, out var handler))
        {
            return handler;
        }

        return null;
    }
}
