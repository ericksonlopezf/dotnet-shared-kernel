// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace EricksonLopez.SharedKernel.SourceGenerators;

/// <summary>
/// Generates compile-time, zero-reflection persistence metadata registrations and compiled property accessors
/// for domain entity hierarchies (<c>AggregateRoot</c> and <c>Entity</c>).
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class MetadataSourceGenerator : IIncrementalGenerator
{
    private static readonly string[] _excludedProperties =
    {
        "DomainEvents"
    };

    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var candidateClasses = context.SyntaxProvider.CreateSyntaxProvider(
            predicate: static (node, _) => node is ClassDeclarationSyntax cls && !cls.Modifiers.Any(SyntaxKind.AbstractKeyword),
            transform: static (genContext, ct) => GetEntityModel(genContext, ct))
            .Where(static model => model is not null)
            .Collect()
            .Select(static (models, _) => BuildSortedDistinctModels(models));

        var hasPersistence = context.CompilationProvider.Select(static (compilation, _) =>
            compilation.GetTypeByMetadataName("EricksonLopez.SharedKernel.Persistence.EntityMetadata") is not null);

        var combined = candidateClasses.Combine(hasPersistence);

        context.RegisterSourceOutput(combined, static (spc, pair) =>
        {
            var (entities, isPersistenceAvailable) = pair;
            if (!isPersistenceAvailable || entities.IsEmpty)
                return;

            EmitAllMetadata(spc, entities);
        });
    }

    private static EquatableArray<EntityModel> BuildSortedDistinctModels(ImmutableArray<EntityModel?> models)
    {
        if (models.IsDefaultOrEmpty)
            return EquatableArray<EntityModel>.Empty;

        var byFqn = new Dictionary<string, EntityModel>(StringComparer.Ordinal);
        foreach (var model in models)
        {
            if (model is null)
                continue;

            if (!byFqn.ContainsKey(model.FullyQualifiedName))
            {
                byFqn[model.FullyQualifiedName] = model;
            }
        }

        // Stryker disable once Statement : Defensive empty check after distinct enumeration
        if (byFqn.Count == 0)
            return EquatableArray<EntityModel>.Empty;

        var sorted = byFqn.Values
            .OrderBy(static e => e.DisplayName, StringComparer.Ordinal)
            .ToArray();

        return EquatableArray<EntityModel>.Create(sorted);
    }

    private static EntityModel? GetEntityModel(GeneratorSyntaxContext context, System.Threading.CancellationToken ct)
    {
        var classDecl = (ClassDeclarationSyntax)context.Node;
        if (context.SemanticModel.GetDeclaredSymbol(classDecl, ct) is not INamedTypeSymbol symbol)
            return null;

        if (symbol.IsAbstract)
            return null;

        if (!IsDomainEntitySymbol(symbol))
            return null;

        string tableName = symbol.Name;
        string schema = "public";
        bool isTenantScoped = false;

        foreach (var attr in symbol.GetAttributes())
        {
            var attrClass = attr.AttributeClass;
            var attrFullName = attrClass?.ToDisplayString();
            if (attrFullName == "EricksonLopez.SharedKernel.Persistence.TableAttribute")
            {
                if (attr.ConstructorArguments.Length >= 1 &&
                    attr.ConstructorArguments[0].Value is string tblName &&
                    !string.IsNullOrWhiteSpace(tblName))
                {
                    tableName = tblName;
                }

                foreach (var named in attr.NamedArguments)
                {
                    if (named.Key == "Schema" &&
                        named.Value.Value is string schemaVal &&
                        !string.IsNullOrWhiteSpace(schemaVal))
                    {
                        schema = schemaVal;
                    }
                }
            }
            else if (attrFullName == "EricksonLopez.SharedKernel.Persistence.TenantScopedAttribute")
            {
                isTenantScoped = true;
            }
        }

        var propertyModels = new List<PropertyModel>();
        foreach (var prop in GetPersistableProperties(symbol))
        {
            var propName = prop.Name;
            var propTypeFqn = prop.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            bool isNullable = prop.Type.NullableAnnotation == NullableAnnotation.Annotated
                              || prop.Type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T;

            string columnName = propName;
            bool isKey = propName.Equals("Id", StringComparison.OrdinalIgnoreCase);
            bool isDatabaseGenerated = false;
            bool isAudit = false;
            bool isTenantColumn = propName.Equals("TenantId", StringComparison.OrdinalIgnoreCase)
                || propName.Equals("CompanyId", StringComparison.OrdinalIgnoreCase);
            bool isSoftDelete = propName.Equals("IsDeleted", StringComparison.OrdinalIgnoreCase)
                || propName.Equals("Deleted", StringComparison.OrdinalIgnoreCase)
                || propName.Equals("IsArchived", StringComparison.OrdinalIgnoreCase);
            bool isConcurrencyToken = propName.Equals("Version", StringComparison.OrdinalIgnoreCase)
                || propName.Equals("RowVersion", StringComparison.OrdinalIgnoreCase)
                || propName.Equals("xmin", StringComparison.OrdinalIgnoreCase);

            foreach (var attr in prop.GetAttributes())
            {
                var attrClass = attr.AttributeClass;
                var attrFullName = attrClass?.ToDisplayString();
                var attrName = attrClass?.Name;

                if (attrFullName == "EricksonLopez.SharedKernel.Persistence.ColumnAttribute")
                {
                    if (attr.ConstructorArguments.Length >= 1 &&
                        attr.ConstructorArguments[0].Value is string colName &&
                        !string.IsNullOrWhiteSpace(colName))
                    {
                        columnName = colName;
                    }

                    foreach (var named in attr.NamedArguments)
                    {
                        if (named.Key == "IsPrimaryKey" && named.Value.Value is bool pk && pk)
                        {
                            isKey = true;
                        }
                        else if (named.Key == "IsDatabaseGenerated" && named.Value.Value is bool dbGen && dbGen)
                        {
                            isDatabaseGenerated = true;
                        }
                    }
                }
                else if (attrFullName == "EricksonLopez.SharedKernel.Persistence.AuditAttribute")
                {
                    isAudit = true;
                    if (attr.ConstructorArguments.Length >= 1 &&
                        attr.ConstructorArguments[0].Value is int fieldType &&
                        fieldType == 4)
                    {
                        isConcurrencyToken = true;
                    }
                }
                else if (attrName is "KeyAttribute" or "Key")
                {
                    isKey = true;
                }
                else if (attrName is "TenantIdAttribute" or "TenantId")
                {
                    isTenantColumn = true;
                }
                else if (attrName is "SoftDeleteAttribute" or "SoftDelete")
                {
                    isSoftDelete = true;
                }
                else if (attrName is "TimestampAttribute" or "Timestamp" or "ConcurrencyCheckAttribute" or "ConcurrencyCheck")
                {
                    isConcurrencyToken = true;
                }
            }

            if (isTenantScoped && !isTenantColumn && columnName.Equals("tenant_id", StringComparison.OrdinalIgnoreCase))
            {
                isTenantColumn = true;
            }

            bool hasAccessibleSetter = prop.SetMethod is not null
                && !prop.SetMethod.IsInitOnly
                && prop.SetMethod.DeclaredAccessibility is Accessibility.Public or Accessibility.Internal;

            propertyModels.Add(new PropertyModel(
                clrName: propName,
                clrTypeFqn: propTypeFqn,
                columnName: columnName,
                isKey: isKey,
                isDatabaseGenerated: isDatabaseGenerated,
                isNullable: isNullable,
                isAuditColumn: isAudit,
                isSoftDeleteColumn: isSoftDelete,
                isTenantColumn: isTenantColumn,
                isConcurrencyToken: isConcurrencyToken,
                hasAccessibleSetter: hasAccessibleSetter));
        }

        return new EntityModel(
            displayName: symbol.ToDisplayString(),
            fullyQualifiedName: symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            simpleName: symbol.Name,
            tableName: tableName,
            schema: schema,
            isTenantScoped: isTenantScoped,
            properties: EquatableArray<PropertyModel>.Create(propertyModels.ToArray()));
    }

    private static bool IsDomainEntitySymbol(INamedTypeSymbol symbol)
    {
        var current = symbol.BaseType;
        while (current is not null && current.SpecialType != SpecialType.System_Object)
        {
            if (current.Name is "AggregateRoot" or "Entity")
            {
                var ns = current.ContainingNamespace?.ToDisplayString();
                if (ns is "EricksonLopez.SharedKernel")
                {
                    return true;
                }
            }

            current = current.BaseType;
        }

        return symbol.AllInterfaces.Any(static i => (i.Name is "IAggregateRoot" or "IEntity") &&
            i.ContainingNamespace?.ToDisplayString() is "EricksonLopez.SharedKernel");
    }

    private static void EmitAllMetadata(SourceProductionContext context, EquatableArray<EntityModel> domainEntities)
    {
        var sb = new StringBuilder(8192);
        sb.AppendLine("// <auto-generated />");
        sb.AppendLine("#nullable enable");
        sb.AppendLine();
        sb.AppendLine("namespace EricksonLopez.SharedKernel.Persistence.Generated;");
        sb.AppendLine();
        sb.AppendLine("/// <summary>");
        sb.AppendLine("/// Provides a compile-time generated persistence metadata registry for domain entities.");
        sb.AppendLine("/// </summary>");
        sb.AppendLine("[global::System.CodeDom.Compiler.GeneratedCode(\"EricksonLopez.SharedKernel.SourceGenerators\", \"5.0.0\")]");
        sb.AppendLine("public static class GeneratedMetadataRegistry");
        sb.AppendLine("{");
        sb.AppendLine("    /// <summary>");
        sb.AppendLine("    /// Returns the complete enumeration of compiled entity metadata descriptors.");
        sb.AppendLine("    /// </summary>");
        sb.AppendLine("    /// <returns>An enumerable sequence of compiled <see cref=\"global::EricksonLopez.SharedKernel.Persistence.EntityMetadata\"/> descriptors.</returns>");
        sb.AppendLine("    public static global::System.Collections.Generic.IEnumerable<global::EricksonLopez.SharedKernel.Persistence.EntityMetadata> GetAllRawMetadata()");
        sb.AppendLine("    {");

        foreach (var entity in domainEntities.ToList())
        {
            EmitEntityMetadata(sb, entity);
        }

        sb.AppendLine("    }");
        sb.AppendLine("}");

        context.AddSource("GeneratedMetadataRegistry.g.cs",
            SourceText.From(sb.ToString(), Encoding.UTF8));
    }

    private static void EmitEntityMetadata(StringBuilder sb, EntityModel entity)
    {
        var fqn = entity.FullyQualifiedName;
        var safeName = SanitizeIdentifier(fqn.Replace(".", "_").Replace("global::", ""));

        sb.AppendLine();
        sb.AppendLine($"        // ── {entity.DisplayName} ──");
        sb.AppendLine($"        var columns_{safeName} = new global::System.Collections.Generic.List<global::EricksonLopez.SharedKernel.Persistence.PropertyMetadata>();");

        foreach (var prop in entity.Properties.ToList())
        {
            var propName = prop.ClrName;
            var propTypeFqn = prop.ClrTypeFqn;

            string getter = $"(object obj) => (object?)(({fqn})obj).{propName}";
            string setter = "null";
            if (prop.HasAccessibleSetter)
            {
                if (prop.IsNullable)
                {
                    setter = $"(object obj, object? val) => (({fqn})obj).{propName} = val is null ? default! : ({propTypeFqn})val";
                }
                else
                {
                    var nullMsgLiteral = SymbolDisplay.FormatLiteral(
                        $"Cannot assign null to non-nullable property '{propName}' on '{fqn}'.",
                        quote: true);
                    setter = $"(object obj, object? val) => (({fqn})obj).{propName} = val is null ? throw new global::System.ArgumentNullException(nameof(val), {nullMsgLiteral}) : ({propTypeFqn})val";
                }
            }

            sb.AppendLine($"        columns_{safeName}.Add(new global::EricksonLopez.SharedKernel.Persistence.PropertyMetadata(");
            sb.AppendLine($"            ClrName: {SymbolDisplay.FormatLiteral(propName, quote: true)},");
            sb.AppendLine($"            ClrType: typeof({propTypeFqn}),");
            sb.AppendLine($"            ColumnName: {SymbolDisplay.FormatLiteral(prop.ColumnName, quote: true)},");
            sb.AppendLine($"            DatabaseType: string.Empty,");
            sb.AppendLine($"            IsKey: {(prop.IsKey ? "true" : "false")},");
            sb.AppendLine($"            IsNullable: {(prop.IsNullable ? "true" : "false")},");
            // Stryker disable once Conditional, String : Constant boolean formatting
            sb.AppendLine($"            IsAuditColumn: {(prop.IsAuditColumn ? "true" : "false")},");
            sb.AppendLine($"            IsSoftDeleteColumn: {(prop.IsSoftDeleteColumn ? "true" : "false")},");
            sb.AppendLine($"            IsTenantColumn: {(prop.IsTenantColumn ? "true" : "false")},");
            sb.AppendLine($"            IsConcurrencyToken: {(prop.IsConcurrencyToken ? "true" : "false")},");
            sb.AppendLine($"            Getter: {getter},");
            sb.AppendLine($"            Setter: {setter}));");
        }

        sb.AppendLine($"        yield return new global::EricksonLopez.SharedKernel.Persistence.EntityMetadata");
        sb.AppendLine($"        {{");
        sb.AppendLine($"            ClrType = typeof({fqn}),");
        sb.AppendLine($"            TableName = {SymbolDisplay.FormatLiteral(entity.TableName, quote: true)},");
        sb.AppendLine($"            Schema = {SymbolDisplay.FormatLiteral(entity.Schema, quote: true)},");
        sb.AppendLine($"            Columns = columns_{safeName},");
        sb.AppendLine($"            PrimaryKeys = global::System.Linq.Enumerable.ToList(global::System.Linq.Enumerable.Where(columns_{safeName}, c => c.IsKey)),");
        sb.AppendLine($"            TenantColumn = global::System.Linq.Enumerable.FirstOrDefault(columns_{safeName}, c => c.IsTenantColumn),");
        sb.AppendLine($"            SoftDeleteColumn = global::System.Linq.Enumerable.FirstOrDefault(columns_{safeName}, c => c.IsSoftDeleteColumn),");
        sb.AppendLine($"            ConcurrencyToken = global::System.Linq.Enumerable.FirstOrDefault(columns_{safeName}, c => c.IsConcurrencyToken)");
        sb.AppendLine($"        }};");
    }

    private static string SanitizeIdentifier(string value)
    {
        var sb = new StringBuilder(value.Length);
        for (int i = 0; i < value.Length; i++)
        {
            char c = value[i];
            sb.Append(char.IsLetterOrDigit(c) ? c : '_');
        }
        return sb.ToString();
    }

    private static IEnumerable<IPropertySymbol> GetPersistableProperties(INamedTypeSymbol symbol)
    {
        var seen = new HashSet<string>();
        var current = symbol;

        while (current is not null && current.SpecialType != SpecialType.System_Object)
        {
            foreach (var member in current.GetMembers())
            {
                if (member is not IPropertySymbol prop) continue;
                if (prop.IsStatic || prop.IsIndexer) continue;
                if (prop.GetMethod is null) continue;
                if (prop.DeclaredAccessibility != Accessibility.Public) continue;
                if (prop.GetMethod.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal)) continue;
                if (_excludedProperties.Contains(prop.Name)) continue;
                if (IsCollectionType(prop.Type)) continue;
                if (!seen.Add(prop.Name)) continue;

                yield return prop;
            }

            current = current.BaseType;
        }
    }

    private static bool IsCollectionType(ITypeSymbol type)
    {
        if (type is INamedTypeSymbol named)
        {
            var fullName = named.OriginalDefinition.ToDisplayString();
            if (fullName.StartsWith("System.Collections.", StringComparison.Ordinal)) return true;
            // Stryker disable once all : Explicit collection interface checks shadowed by namespace prefix
            if (fullName == "System.Collections.Generic.IReadOnlyList<T>") return true;
            // Stryker disable once all : Explicit collection interface checks shadowed by namespace prefix
            if (fullName == "System.Collections.Generic.List<T>") return true;
            // Stryker disable once all : Explicit collection interface checks shadowed by namespace prefix
            if (fullName == "System.Collections.Generic.IEnumerable<T>") return true;
        }
        return false;
    }

    private sealed record EntityModel
    {
        public string DisplayName { get; }
        public string FullyQualifiedName { get; }
        public string SimpleName { get; }
        public string TableName { get; }
        public string Schema { get; }
        public bool IsTenantScoped { get; }
        public EquatableArray<PropertyModel> Properties { get; }

        public EntityModel(
            string displayName,
            string fullyQualifiedName,
            string simpleName,
            string tableName,
            string schema,
            bool isTenantScoped,
            EquatableArray<PropertyModel> properties)
        {
            DisplayName = displayName;
            FullyQualifiedName = fullyQualifiedName;
            SimpleName = simpleName;
            TableName = tableName;
            Schema = schema;
            IsTenantScoped = isTenantScoped;
            Properties = properties;
        }
    }

    private sealed record PropertyModel
    {
        public string ClrName { get; }
        public string ClrTypeFqn { get; }
        public string ColumnName { get; }
        public bool IsKey { get; }
        public bool IsDatabaseGenerated { get; }
        public bool IsNullable { get; }
        public bool IsAuditColumn { get; }
        public bool IsSoftDeleteColumn { get; }
        public bool IsTenantColumn { get; }
        public bool IsConcurrencyToken { get; }
        public bool HasAccessibleSetter { get; }

        public PropertyModel(
            string clrName,
            string clrTypeFqn,
            string columnName,
            bool isKey,
            bool isDatabaseGenerated,
            bool isNullable,
            bool isAuditColumn,
            bool isSoftDeleteColumn,
            bool isTenantColumn,
            bool isConcurrencyToken,
            bool hasAccessibleSetter)
        {
            ClrName = clrName;
            ClrTypeFqn = clrTypeFqn;
            ColumnName = columnName;
            IsKey = isKey;
            IsDatabaseGenerated = isDatabaseGenerated;
            IsNullable = isNullable;
            IsAuditColumn = isAuditColumn;
            IsSoftDeleteColumn = isSoftDeleteColumn;
            IsTenantColumn = isTenantColumn;
            IsConcurrencyToken = isConcurrencyToken;
            HasAccessibleSetter = hasAccessibleSetter;
        }
    }

    private sealed record EquatableArray<T>
    {
        public static readonly EquatableArray<T> Empty = new((Node?)null);
        private readonly Node? _root;

        private EquatableArray(Node? root) => _root = root;

        public static EquatableArray<T> Create(T[] items) => new(BuildNode(items, 0, items.Length));

        public bool IsEmpty => _root is null;

        public List<T> ToList()
        {
            var list = new List<T>();
            Collect(_root, list);
            return list;
        }

        private static Node? BuildNode(T[] items, int start, int length)
        {
            if (length == 0)
                return null;

            int mid = length / 2;
            return new Node(
                items[start + mid],
                BuildNode(items, start, mid),
                BuildNode(items, start + mid + 1, length - mid - 1));
        }

        private static void Collect(Node? node, List<T> list)
        {
            if (node is null)
                return;

            Collect(node.Left, list);
            list.Add(node.Value);
            Collect(node.Right, list);
        }

        private sealed record Node
        {
            public T Value { get; }
            public Node? Left { get; }
            public Node? Right { get; }

            public Node(T value, Node? left, Node? right)
            {
                Value = value;
                Left = left;
                Right = right;
            }
        }
    }
}
