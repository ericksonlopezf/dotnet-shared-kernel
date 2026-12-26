// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace EricksonLopez.SharedKernel.ArchitectureTests;

internal static class ArchitectureReflectionVerifier
{
    private static readonly OpCode[] _singleByteOpCodes = new OpCode[256];
    private static readonly OpCode[] _multiByteOpCodes = new OpCode[256];

    static ArchitectureReflectionVerifier()
    {
        foreach (var field in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            if (field.FieldType != typeof(OpCode))
            {
                continue;
            }

            var opCode = (OpCode)field.GetValue(null)!;
            var value = unchecked((ushort)opCode.Value);
            if (value < 0x100)
            {
                _singleByteOpCodes[value] = opCode;
            }
            else if ((value & 0xFF00) == 0xFE00)
            {
                _multiByteOpCodes[value & 0xFF] = opCode;
            }
        }
    }

    public static string GetEffectiveNamespace(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        return GetOutermostDeclaringType(type).Namespace ?? string.Empty;
    }

    public static IReadOnlyList<string> FindForbiddenDependencies(
        Assembly assembly,
        params string[] forbiddenPrefixes) =>
        FindForbiddenDependencies(assembly, typeFilter: null, forbiddenPrefixes);

    public static IReadOnlyList<string> FindForbiddenDependencies(
        Assembly assembly,
        Func<Type, bool>? typeFilter,
        params string[] forbiddenPrefixes)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentNullException.ThrowIfNull(forbiddenPrefixes);

        var failures = new HashSet<string>(StringComparer.Ordinal);

        if (typeFilter is null)
        {
            foreach (var referencedAssembly in assembly.GetReferencedAssemblies())
            {
                var referencedName = referencedAssembly.Name;
                if (!string.IsNullOrEmpty(referencedName) && MatchesAnyPrefix(referencedName, forbiddenPrefixes))
                {
                    failures.Add($"AssemblyRef:{referencedName}");
                }
            }

            ScanPeMetadataReferences(assembly, forbiddenPrefixes, failures);
        }

        foreach (var type in GetLoadableTypes(assembly))
        {
            var rootType = GetOutermostDeclaringType(type);
            if (typeFilter is not null && !typeFilter(rootType))
            {
                continue;
            }

            var visitedTypes = new HashSet<Type>();
            InspectHostType(type, visitedTypes, forbiddenPrefixes, failures);
        }

        return failures.OrderBy(static x => x, StringComparer.Ordinal).ToArray();
    }

    public static IReadOnlyList<string> FindNonAbstractSubclassesOfOpenGeneric(
        Assembly assembly,
        Type openGenericBase)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentNullException.ThrowIfNull(openGenericBase);

        var violations = new List<string>();
        foreach (var type in GetLoadableTypes(assembly))
        {
            if (!type.IsClass || type.IsAbstract)
            {
                continue;
            }

            if (InheritsFromOpenGeneric(type, openGenericBase))
            {
                violations.Add(type.FullName ?? type.Name);
            }
        }

        violations.Sort(StringComparer.Ordinal);
        return violations;
    }

    private static bool InheritsFromOpenGeneric(Type candidate, Type openGenericBase)
    {
        var current = candidate.BaseType;
        while (current is not null && current != typeof(object))
        {
            if (current.IsGenericType && current.GetGenericTypeDefinition() == openGenericBase)
            {
                return true;
            }

            current = current.BaseType;
        }

        return false;
    }

    private static Type GetOutermostDeclaringType(Type type)
    {
        var current = type;
        while (current.DeclaringType is not null)
        {
            current = current.DeclaringType;
        }

        return current;
    }

    private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.OfType<Type>();
        }
    }

    private static void ScanPeMetadataReferences(
        Assembly assembly,
        string[] forbiddenPrefixes,
        HashSet<string> failures)
    {
        var location = assembly.Location;
        if (string.IsNullOrEmpty(location) || !File.Exists(location))
        {
            return;
        }

        using var stream = File.OpenRead(location);
        using var peReader = new PEReader(stream);
        if (!peReader.HasMetadata)
        {
            return;
        }

        var metadataReader = peReader.GetMetadataReader();

        foreach (var asmRefHandle in metadataReader.AssemblyReferences)
        {
            var asmRef = metadataReader.GetAssemblyReference(asmRefHandle);
            var asmName = metadataReader.GetString(asmRef.Name);
            if (MatchesAnyPrefix(asmName, forbiddenPrefixes))
            {
                failures.Add($"AssemblyRef:{asmName}");
            }
        }

        foreach (var typeRefHandle in metadataReader.TypeReferences)
        {
            var typeRef = metadataReader.GetTypeReference(typeRefHandle);
            var ns = metadataReader.GetString(typeRef.Namespace);
            var name = metadataReader.GetString(typeRef.Name);
            var fullName = string.IsNullOrEmpty(ns) ? name : $"{ns}.{name}";

            if (MatchesAnyPrefix(ns, forbiddenPrefixes) || MatchesAnyPrefix(fullName, forbiddenPrefixes))
            {
                failures.Add($"TypeRef:{fullName}");
            }
        }
    }

    private static void InspectHostType(
        Type hostType,
        HashSet<Type> visitedTypes,
        string[] forbiddenPrefixes,
        HashSet<string> failures)
    {
        const BindingFlags DeclaredAll =
            BindingFlags.Public |
            BindingFlags.NonPublic |
            BindingFlags.Instance |
            BindingFlags.Static |
            BindingFlags.DeclaredOnly;

        var hostLabel = hostType.FullName ?? hostType.Name;

        if (hostType.BaseType is not null)
        {
            CheckReferencedType(hostLabel, hostType.BaseType, visitedTypes, forbiddenPrefixes, failures);
        }

        foreach (var iface in hostType.GetInterfaces())
        {
            CheckReferencedType(hostLabel, iface, visitedTypes, forbiddenPrefixes, failures);
        }

        if (hostType.IsGenericType)
        {
            foreach (var genericArg in hostType.GetGenericArguments())
            {
                CheckReferencedType(hostLabel, genericArg, visitedTypes, forbiddenPrefixes, failures);
            }
        }

        InspectCustomAttributes(hostLabel, CustomAttributeData.GetCustomAttributes(hostType), visitedTypes, forbiddenPrefixes, failures);

        foreach (var field in hostType.GetFields(DeclaredAll))
        {
            CheckReferencedType(hostLabel, field.FieldType, visitedTypes, forbiddenPrefixes, failures);
            foreach (var reqMod in field.GetRequiredCustomModifiers())
            {
                CheckReferencedType(hostLabel, reqMod, visitedTypes, forbiddenPrefixes, failures);
            }

            foreach (var optMod in field.GetOptionalCustomModifiers())
            {
                CheckReferencedType(hostLabel, optMod, visitedTypes, forbiddenPrefixes, failures);
            }

            InspectCustomAttributes(hostLabel, CustomAttributeData.GetCustomAttributes(field), visitedTypes, forbiddenPrefixes, failures);
        }

        foreach (var prop in hostType.GetProperties(DeclaredAll))
        {
            CheckReferencedType(hostLabel, prop.PropertyType, visitedTypes, forbiddenPrefixes, failures);
            foreach (var indexParam in prop.GetIndexParameters())
            {
                InspectParameter(hostLabel, indexParam, visitedTypes, forbiddenPrefixes, failures);
            }

            InspectCustomAttributes(hostLabel, CustomAttributeData.GetCustomAttributes(prop), visitedTypes, forbiddenPrefixes, failures);
        }

        foreach (var evt in hostType.GetEvents(DeclaredAll))
        {
            if (evt.EventHandlerType is not null)
            {
                CheckReferencedType(hostLabel, evt.EventHandlerType, visitedTypes, forbiddenPrefixes, failures);
            }

            InspectCustomAttributes(hostLabel, CustomAttributeData.GetCustomAttributes(evt), visitedTypes, forbiddenPrefixes, failures);
        }

        foreach (var ctor in hostType.GetConstructors(DeclaredAll))
        {
            InspectMethodBase(hostType, hostLabel, ctor, visitedTypes, forbiddenPrefixes, failures);
        }

        foreach (var method in hostType.GetMethods(DeclaredAll))
        {
            InspectParameter(hostLabel, method.ReturnParameter, visitedTypes, forbiddenPrefixes, failures);
            InspectMethodBase(hostType, hostLabel, method, visitedTypes, forbiddenPrefixes, failures);
        }
    }

    private static void InspectMethodBase(
        Type hostType,
        string hostLabel,
        MethodBase method,
        HashSet<Type> visitedTypes,
        string[] forbiddenPrefixes,
        HashSet<string> failures)
    {
        InspectCustomAttributes(hostLabel, CustomAttributeData.GetCustomAttributes(method), visitedTypes, forbiddenPrefixes, failures);

        if (method.IsGenericMethod)
        {
            foreach (var genericArg in method.GetGenericArguments())
            {
                CheckReferencedType(hostLabel, genericArg, visitedTypes, forbiddenPrefixes, failures);
            }
        }

        foreach (var parameter in method.GetParameters())
        {
            InspectParameter(hostLabel, parameter, visitedTypes, forbiddenPrefixes, failures);
        }

        MethodBody? body;
        try
        {
            body = method.GetMethodBody();
        }
        catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException)
        {
            return;
        }

        if (body is null)
        {
            return;
        }

        foreach (var local in body.LocalVariables)
        {
            CheckReferencedType(hostLabel, local.LocalType, visitedTypes, forbiddenPrefixes, failures);
        }

        foreach (var clause in body.ExceptionHandlingClauses)
        {
            if (clause.Flags == ExceptionHandlingClauseOptions.Clause && clause.CatchType is not null)
            {
                CheckReferencedType(hostLabel, clause.CatchType, visitedTypes, forbiddenPrefixes, failures);
            }
        }

        var il = body.GetILAsByteArray();
        if (il is { Length: > 0 })
        {
            ScanMethodIlTokens(hostType, hostLabel, method, il, visitedTypes, forbiddenPrefixes, failures);
        }
    }

    private static void ScanMethodIlTokens(
        Type hostType,
        string hostLabel,
        MethodBase method,
        byte[] il,
        HashSet<Type> visitedTypes,
        string[] forbiddenPrefixes,
        HashSet<string> failures)
    {
        var genericTypeArgs = hostType.IsGenericType ? hostType.GetGenericArguments() : Type.EmptyTypes;
        var genericMethodArgs = method.IsGenericMethod ? method.GetGenericArguments() : Type.EmptyTypes;
        var module = hostType.Module;

        var offset = 0;
        while (offset < il.Length)
        {
            OpCode opCode;
            var code = il[offset++];
            if (code == 0xFE)
            {
                if (offset >= il.Length)
                {
                    break;
                }

                opCode = _multiByteOpCodes[il[offset++]];
            }
            else
            {
                opCode = _singleByteOpCodes[code];
            }

            switch (opCode.OperandType)
            {
                case OperandType.InlineNone:
                    break;

                case OperandType.ShortInlineBrTarget:
                case OperandType.ShortInlineI:
                case OperandType.ShortInlineVar:
                    offset += 1;
                    break;

                case OperandType.InlineVar:
                    offset += 2;
                    break;

                case OperandType.InlineBrTarget:
                case OperandType.InlineI:
                case OperandType.ShortInlineR:
                case OperandType.InlineString:
                case OperandType.InlineSig:
                    offset += 4;
                    break;

                case OperandType.InlineI8:
                case OperandType.InlineR:
                    offset += 8;
                    break;

                case OperandType.InlineSwitch:
                    if (offset + 4 > il.Length)
                    {
                        return;
                    }

                    var targetCount = BitConverter.ToInt32(il, offset);
                    offset += 4 + (targetCount * 4);
                    break;

                case OperandType.InlineType:
                case OperandType.InlineMethod:
                case OperandType.InlineField:
                case OperandType.InlineTok:
                    if (offset + 4 > il.Length)
                    {
                        return;
                    }

                    var metadataToken = BitConverter.ToInt32(il, offset);
                    offset += 4;
                    InspectResolvedToken(module, metadataToken, genericTypeArgs, genericMethodArgs, hostLabel, visitedTypes, forbiddenPrefixes, failures);
                    break;

                default:
                    return;
            }
        }
    }

    private static void InspectResolvedToken(
        Module module,
        int metadataToken,
        Type[] genericTypeArgs,
        Type[] genericMethodArgs,
        string hostLabel,
        HashSet<Type> visitedTypes,
        string[] forbiddenPrefixes,
        HashSet<string> failures)
    {
        MemberInfo? member;
        try
        {
            member = module.ResolveMember(metadataToken, genericTypeArgs, genericMethodArgs);
        }
        catch (Exception ex) when (
            ex is ArgumentException
                or BadImageFormatException
                or MissingMemberException
                or TypeLoadException
                or FileNotFoundException
                or NotSupportedException)
        {
            return;
        }

        switch (member)
        {
            case Type resolvedType:
                CheckReferencedType(hostLabel, resolvedType, visitedTypes, forbiddenPrefixes, failures);
                break;

            case FieldInfo fieldInfo:
                if (fieldInfo.DeclaringType is not null)
                {
                    CheckReferencedType(hostLabel, fieldInfo.DeclaringType, visitedTypes, forbiddenPrefixes, failures);
                }

                CheckReferencedType(hostLabel, fieldInfo.FieldType, visitedTypes, forbiddenPrefixes, failures);
                break;

            case MethodBase methodBase:
                if (methodBase.DeclaringType is not null)
                {
                    CheckReferencedType(hostLabel, methodBase.DeclaringType, visitedTypes, forbiddenPrefixes, failures);
                }

                if (methodBase is MethodInfo methodInfo)
                {
                    CheckReferencedType(hostLabel, methodInfo.ReturnType, visitedTypes, forbiddenPrefixes, failures);
                }

                if (methodBase.IsGenericMethod)
                {
                    foreach (var arg in methodBase.GetGenericArguments())
                    {
                        CheckReferencedType(hostLabel, arg, visitedTypes, forbiddenPrefixes, failures);
                    }
                }

                foreach (var param in methodBase.GetParameters())
                {
                    CheckReferencedType(hostLabel, param.ParameterType, visitedTypes, forbiddenPrefixes, failures);
                }

                break;
        }
    }

    private static void InspectParameter(
        string hostLabel,
        ParameterInfo parameter,
        HashSet<Type> visitedTypes,
        string[] forbiddenPrefixes,
        HashSet<string> failures)
    {
        CheckReferencedType(hostLabel, parameter.ParameterType, visitedTypes, forbiddenPrefixes, failures);
        foreach (var reqMod in parameter.GetRequiredCustomModifiers())
        {
            CheckReferencedType(hostLabel, reqMod, visitedTypes, forbiddenPrefixes, failures);
        }

        foreach (var optMod in parameter.GetOptionalCustomModifiers())
        {
            CheckReferencedType(hostLabel, optMod, visitedTypes, forbiddenPrefixes, failures);
        }

        InspectCustomAttributes(hostLabel, CustomAttributeData.GetCustomAttributes(parameter), visitedTypes, forbiddenPrefixes, failures);
    }

    private static void InspectCustomAttributes(
        string hostLabel,
        IList<CustomAttributeData> attributes,
        HashSet<Type> visitedTypes,
        string[] forbiddenPrefixes,
        HashSet<string> failures)
    {
        foreach (var attr in attributes)
        {
            CheckReferencedType(hostLabel, attr.AttributeType, visitedTypes, forbiddenPrefixes, failures);
            foreach (var arg in attr.ConstructorArguments)
            {
                InspectCustomAttributeTypedArgument(hostLabel, arg, visitedTypes, forbiddenPrefixes, failures);
            }

            foreach (var namedArg in attr.NamedArguments)
            {
                InspectCustomAttributeTypedArgument(hostLabel, namedArg.TypedValue, visitedTypes, forbiddenPrefixes, failures);
            }
        }
    }

    private static void InspectCustomAttributeTypedArgument(
        string hostLabel,
        CustomAttributeTypedArgument argument,
        HashSet<Type> visitedTypes,
        string[] forbiddenPrefixes,
        HashSet<string> failures)
    {
        CheckReferencedType(hostLabel, argument.ArgumentType, visitedTypes, forbiddenPrefixes, failures);
        if (argument.Value is Type typeValue)
        {
            CheckReferencedType(hostLabel, typeValue, visitedTypes, forbiddenPrefixes, failures);
        }
        else if (argument.Value is IReadOnlyCollection<CustomAttributeTypedArgument> nestedArguments)
        {
            foreach (var nested in nestedArguments)
            {
                InspectCustomAttributeTypedArgument(hostLabel, nested, visitedTypes, forbiddenPrefixes, failures);
            }
        }
    }

    private static void CheckReferencedType(
        string hostLabel,
        Type? referencedType,
        HashSet<Type> visitedTypes,
        string[] forbiddenPrefixes,
        HashSet<string> failures)
    {
        if (referencedType is null)
        {
            return;
        }

        if (referencedType.HasElementType)
        {
            CheckReferencedType(hostLabel, referencedType.GetElementType(), visitedTypes, forbiddenPrefixes, failures);
            return;
        }

        if (!visitedTypes.Add(referencedType))
        {
            return;
        }

        if (referencedType.IsGenericParameter)
        {
            foreach (var constraint in referencedType.GetGenericParameterConstraints())
            {
                CheckReferencedType(hostLabel, constraint, visitedTypes, forbiddenPrefixes, failures);
            }

            return;
        }

        if (referencedType.IsGenericType)
        {
            if (!referencedType.IsGenericTypeDefinition)
            {
                CheckReferencedType(hostLabel, referencedType.GetGenericTypeDefinition(), visitedTypes, forbiddenPrefixes, failures);
            }

            foreach (var genericArg in referencedType.GetGenericArguments())
            {
                CheckReferencedType(hostLabel, genericArg, visitedTypes, forbiddenPrefixes, failures);
            }
        }

        if (referencedType.DeclaringType is not null)
        {
            CheckReferencedType(hostLabel, referencedType.DeclaringType, visitedTypes, forbiddenPrefixes, failures);
        }

        var ns = GetEffectiveNamespace(referencedType);
        var fullName = referencedType.FullName ?? referencedType.Name;
        var assemblyName = referencedType.Assembly.GetName().Name ?? string.Empty;

        if (MatchesAnyPrefix(ns, forbiddenPrefixes) ||
            MatchesAnyPrefix(fullName, forbiddenPrefixes) ||
            MatchesAnyPrefix(assemblyName, forbiddenPrefixes))
        {
            failures.Add($"{hostLabel} -> {fullName}");
        }
    }

    private static bool MatchesAnyPrefix(string? candidate, string[] forbiddenPrefixes)
    {
        if (string.IsNullOrEmpty(candidate))
        {
            return false;
        }

        foreach (var prefix in forbiddenPrefixes)
        {
            if (candidate.Equals(prefix, StringComparison.OrdinalIgnoreCase) ||
                candidate.StartsWith(prefix + ".", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
