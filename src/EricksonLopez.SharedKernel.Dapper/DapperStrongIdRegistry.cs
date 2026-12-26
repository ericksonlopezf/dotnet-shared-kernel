// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using Dapper;
using EricksonLopez.DomainPrimitives;

namespace EricksonLopez.SharedKernel.Dapper;

/// <summary>
/// Provides methods to register Dapper type handlers for strongly-typed domain identifiers.
/// </summary>
/// <remarks>
/// Registration should occur once during application startup or composition root configuration.
/// </remarks>
public static class DapperStrongIdRegistry
{
    /// <summary>
    /// Registers a Dapper type handler for the specified strongly-typed identifier.
    /// </summary>
    /// <remarks>
    /// <see cref="StrongIdTypeHandler{TSelf, TValue}"/> itself is zero-reflection and Native AOT compatible; however,
    /// <c>Dapper 2.1.86</c>'s <c>SqlMapper.AddTypeHandler</c> instantiates <c>TypeHandlerCache&lt;&gt;</c> via
    /// <c>MakeGenericType</c> at runtime, so calling this helper under <c>PublishAot=true</c> requires <c>Dapper.AOT</c>
    /// or guarding with <c>RuntimeFeature.IsDynamicCodeSupported</c>.
    /// </remarks>
    /// <typeparam name="TSelf">The strongly-typed identifier type.</typeparam>
    /// <typeparam name="TValue">The underlying primitive value type.</typeparam>
    public static void Register<TSelf, TValue>()
        where TSelf : struct, IStrongId<TSelf, TValue>
        where TValue : notnull, IEquatable<TValue>
    {
        SqlMapper.AddTypeHandler<TSelf>(
            new StrongIdTypeHandler<TSelf, TValue>());
    }

    /// <summary>
    /// Scans an assembly and registers Dapper type handlers for all concrete types implementing <see cref="IStrongId{TSelf,TValue}"/>.
    /// </summary>
    /// <param name="assembly">The assembly to scan for strongly-typed identifier types.</param>
    /// <exception cref="ArgumentNullException"><paramref name="assembly"/> is <see langword="null"/>.</exception>
    /// <remarks>
    /// <para>
    /// Native AOT and trimming incompatible: this method uses reflection-based
    /// assembly scanning (<see cref="System.Reflection.Assembly.GetTypes"/>) and
    /// constructs generic <see cref="StrongIdTypeHandler{TSelf,TValue}"/> instances
    /// via <c>Activator.CreateInstance</c> at runtime. Both operations
    /// are incompatible with Native AOT (<c>IL3050</c>) and Trimming (<c>IL2026</c>).
    /// </para>
    /// <para>
    /// AOT-safe alternative: register each strongly-typed identifier explicitly
    /// using <see cref="Register{TSelf,TValue}()"/> during application startup:
    /// </para>
    /// <code>
    /// DapperStrongIdRegistry.Register&lt;OrderId, Guid&gt;();
    /// DapperStrongIdRegistry.Register&lt;CustomerId, Guid&gt;();
    /// </code>
    /// <para>
    /// Use this overload only in non-AOT, non-trimmed environments
    /// (e.g., traditional ASP.NET Core without <c>PublishAot=true</c> or
    /// <c>PublishTrimmed=true</c>) and only during application composition startup,
    /// never in hot paths.
    /// </para>
    /// </remarks>
    [RequiresUnreferencedCode("Assembly scanning relies on dynamic reflection which is incompatible with trimming.")]
    [RequiresDynamicCode("Constructing generic TypeHandlers at runtime requires dynamic code generation.")]
    public static void RegisterFromAssembly(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);

        IEnumerable<Type> types;

        try
        {
            types = assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            types = ex.Types.OfType<Type>();
        }

        foreach (var type in types)
        {
            if (type.IsAbstract || type.IsInterface)
                continue;

            var strongIdInterface = type
                .GetInterfaces()
                .FirstOrDefault(static iface =>
                    iface.IsGenericType &&
                    iface.GetGenericTypeDefinition() ==
                    typeof(IStrongId<,>));

            if (strongIdInterface is null)
                continue;

            var genericArguments =
                strongIdInterface.GetGenericArguments();

            var handlerType =
                typeof(StrongIdTypeHandler<,>)
                    .MakeGenericType(genericArguments);

            var handler =
                (SqlMapper.ITypeHandler)
                Activator.CreateInstance(handlerType)!;

            SqlMapper.AddTypeHandler(type, handler);
        }
    }

    /// <summary>
    /// Scans multiple assemblies and registers Dapper type handlers for all concrete types implementing <see cref="IStrongId{TSelf,TValue}"/>.
    /// </summary>
    /// <param name="assemblies">An array of assemblies to scan for strongly-typed identifier types; <see langword="null"/> elements are ignored.</param>
    /// <exception cref="ArgumentNullException"><paramref name="assemblies"/> is <see langword="null"/>.</exception>
    /// <remarks>
    /// This method uses reflection and dynamic code generation and is incompatible with Native AOT and Trimming.
    /// </remarks>
    [RequiresUnreferencedCode("Assembly scanning relies on dynamic reflection which is incompatible with trimming.")]
    [RequiresDynamicCode("Constructing generic TypeHandlers at runtime requires dynamic code generation.")]
    public static void RegisterFromAssemblies(params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(assemblies);

        foreach (var assembly in assemblies)
        {
            if (assembly is not null)
            {
                RegisterFromAssembly(assembly);
            }
        }
    }

    /// <summary>
    /// Scans an assembly and registers Dapper type handlers for all types matching convention or a specified filter.
    /// </summary>
    /// <param name="assembly">The assembly to scan for strongly-typed identifier types.</param>
    /// <param name="filter">An optional predicate to filter eligible types.</param>
    /// <exception cref="ArgumentNullException"><paramref name="assembly"/> is <see langword="null"/>.</exception>
    /// <remarks>
    /// <para>
    /// Native AOT and trimming incompatible: this method relies on reflection and runtime dynamic invocation.
    /// For Native AOT environments, use explicit registration via <see cref="Register{TSelf,TValue}"/> or source generation.
    /// </para>
    /// </remarks>
    [RequiresUnreferencedCode("Convention scanning relies on dynamic reflection which is incompatible with trimming.")]
    [RequiresDynamicCode("Constructing generic TypeHandlers at runtime requires dynamic code generation.")]
    public static void RegisterByConvention(
        Assembly assembly,
        Func<Type, bool>? filter = null)
    {
        ArgumentNullException.ThrowIfNull(assembly);

        IEnumerable<Type> types;

        try
        {
            types = assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            types = ex.Types.OfType<Type>();
        }

        foreach (var type in types)
        {
            if (type.IsAbstract || type.IsInterface)
                continue;

            if (filter is not null && !filter(type))
                continue;

            // Strategy 1: Check for IStrongId<TSelf, TValue>
            var strongIdInterface = type
                .GetInterfaces()
                .FirstOrDefault(static iface =>
                    iface.IsGenericType &&
                    iface.GetGenericTypeDefinition() == typeof(IStrongId<,>));

            if (strongIdInterface is not null)
            {
                var genericArguments = strongIdInterface.GetGenericArguments();
                var handlerType = typeof(StrongIdTypeHandler<,>).MakeGenericType(genericArguments);
                var handler = (SqlMapper.ITypeHandler)Activator.CreateInstance(handlerType)!;
                SqlMapper.AddTypeHandler(type, handler);
                continue;
            }

            // Strategy 2: If no custom filter or custom filter matched, check struct naming / Value property convention
            if (type.IsValueType && !type.IsGenericTypeDefinition && (filter is not null || type.Name.EndsWith("Id", StringComparison.Ordinal)))
            {
                var valueProp = type.GetProperty("Value", BindingFlags.Public | BindingFlags.Instance);
                if (valueProp is null)
                    continue;

                var ctor = type.GetConstructor([valueProp.PropertyType]);
                if (ctor is null)
                    continue;

                var conventionHandlerType = typeof(ConventionStrongIdTypeHandler<>).MakeGenericType(type);
                var handler = (SqlMapper.ITypeHandler)Activator.CreateInstance(conventionHandlerType, valueProp, ctor)!;
                SqlMapper.AddTypeHandler(type, handler);
            }
        }
    }
}

