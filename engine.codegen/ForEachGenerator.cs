using System.Text;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace engine.codegen;

/// <summary>
///     Writes the query and the <c>Run</c> method for systems with a <c>[ForEach]</c> method.
/// </summary>
[Generator]
public sealed class ForEachGenerator : IIncrementalGenerator
{
    private const string Ecs = "global::Engine.Ecs.";
    private const string Systems = "Engine.Ecs.Systems.";

    private static readonly DiagnosticDescriptor InvalidSystem = new(
        "ECS001", "Invalid [ForEach] method", "{0}", "Ecs", DiagnosticSeverity.Error, true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValuesProvider<Result> results = context.SyntaxProvider.ForAttributeWithMetadataName(
            Systems + "ForEachAttribute",
            static (node, _) => node is MethodDeclarationSyntax,
            static (syntax, _) => Generate((IMethodSymbol)syntax.TargetSymbol));

        context.RegisterSourceOutput(results, static (output, result) =>
        {
            if (result.Error is not null)
            {
                Location location = Location.Create(result.Path, result.Span, result.Lines);
                output.ReportDiagnostic(Diagnostic.Create(InvalidSystem, location, result.Error));
                return;
            }

            output.AddSource(result.Name + ".g.cs", result.Source);
        });
    }

    private static Result Generate(IMethodSymbol method)
    {
        INamedTypeSymbol system = method.ContainingType;

        if (!IsPartial(system) || system.ContainingType is not null || !IsSystem(system))
        {
            return Error(method, $"'{system.Name}' must be a partial, non-nested class that derives from BaseSystem");
        }

        if (system.GetMembers().Count(static member => Has(member, "ForEachAttribute")) > 1)
        {
            return Error(method, $"'{system.Name}' has more than one [ForEach] method");
        }

        if (method.IsGenericMethod)
        {
            return Error(method, "A [ForEach] method can't be generic");
        }

        List<string> filters = [];
        HashSet<string> required = [];
        HashSet<string> excluded = [];
        foreach (AttributeData attribute in method.GetAttributes())
        {
            string[] types = attribute.AttributeClass?.TypeArguments.Select(Name).ToArray() ?? [];
            switch (attribute.AttributeClass?.MetadataName)
            {
                case "WithAttribute`1":
                    required.Add(types[0]);
                    filters.Add($"With<{types[0]}>()");
                    break;
                case "WithoutAttribute`1":
                    excluded.Add(types[0]);
                    filters.Add($"Without<{types[0]}>()");
                    break;
                case "WithAnyAttribute`2":
                    filters.Add($"WithAny<{types[0]}, {types[1]}>()");
                    break;
            }
        }

        List<string> resources = [];
        List<string> arguments = [];
        foreach (IParameterSymbol parameter in method.Parameters)
        {
            string type = Name(parameter.Type);
            string? special = type switch
            {
                Ecs + "Entity" => "entity",
                Ecs + "EntityHandle" => "world.Handle(entity)",
                Ecs + "WorldView" => "world",
                _ => null
            };
            bool isResource = Has(parameter, "ResourceAttribute");
            string? modifier = parameter.RefKind switch
            {
                RefKind.None => "",
                RefKind.Ref => "ref ",
                RefKind.In or RefKind.RefReadOnlyParameter => "in ",
                _ => null
            };

            if (special is not null && modifier == "" && !isResource)
            {
                arguments.Add(special);
            }
            else if (special is null && modifier is not null && parameter.Type.IsValueType && isResource)
            {
                arguments.Add($"{modifier}resource{resources.Count}");
                resources.Add(type);
            }
            else if (special is null && modifier is "ref " or "in " && parameter.Type.IsValueType)
            {
                arguments.Add($"{modifier}world.Get<{type}>(entity)");
                required.Add(type);
                filters.Add($"With<{type}>()");
            }
            else
            {
                return Error(parameter,
                    $"'{parameter.Name}' must be a component struct with 'ref' or 'in', a [Resource] struct, or an " +
                    "Entity, EntityHandle or WorldView without modifier or attribute");
            }
        }

        if (required.Count == 0)
        {
            return Error(method, $"'{method.Name}' needs at least one component, as a parameter or in [With<T>]");
        }

        if (required.Overlaps(excluded))
        {
            return Error(method, $"'{method.Name}' never runs, because it needs and excludes the same component");
        }

        StringBuilder source = new("// <auto-generated/>\n#nullable enable\n");
        if (!system.ContainingNamespace.IsGlobalNamespace)
        {
            source.Append($"namespace {system.ContainingNamespace.ToDisplayString()};\n");
        }

        source.Append($$"""

            partial class {{system.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)}}
            {
                private static readonly {{Ecs}}Querying.Query ForEachQuery = new {{Ecs}}Querying.QueryBuilder()

            """);
        foreach (string filter in filters.Distinct())
        {
            source.Append($"        .{filter}\n");
        }

        source.Append($$"""
                    .Build();

                public override void Run({{Ecs}}WorldView world)
                {

            """);
        for (int i = 0; i < resources.Count; i++)
        {
            source.Append($"        ref {resources[i]} resource{i} = ref world.GetResource<{resources[i]}>();\n");
        }

        source.Append($$"""
                    foreach ({{Ecs}}Entity entity in ForEachQuery.AsEnumerator(world))
                    {
                        {{method.Name}}({{string.Join(", ", arguments)}});
                    }
                }
            }

            """);

        return new Result { Name = system.ToDisplayString().Replace('<', '_').Replace('>', '_'), Source = source.ToString() };
    }

    private static bool IsPartial(INamedTypeSymbol type)
    {
        return type.DeclaringSyntaxReferences
            .Select(static reference => reference.GetSyntax())
            .OfType<ClassDeclarationSyntax>()
            .Any(static declaration => declaration.Modifiers.Any(modifier => modifier.Text == "partial"));
    }

    private static bool IsSystem(INamedTypeSymbol type)
    {
        for (INamedTypeSymbol? parent = type.BaseType; parent is not null; parent = parent.BaseType)
        {
            if (parent.ToDisplayString() == Systems + "BaseSystem")
            {
                return true;
            }
        }

        return false;
    }

    private static bool Has(ISymbol symbol, string attribute)
    {
        return symbol.GetAttributes().Any(data => data.AttributeClass?.ToDisplayString() == Systems + attribute);
    }

    private static string Name(ITypeSymbol type)
    {
        return type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    }

    private static Result Error(ISymbol symbol, string message)
    {
        Location location = symbol.Locations[0];
        return new Result
        {
            Error = message,
            Path = location.SourceTree?.FilePath ?? "",
            Span = location.SourceSpan,
            Lines = location.GetLineSpan().Span
        };
    }

    /// <summary>
    ///     Holds the location as plain values instead of an <see cref="ISymbol" /> or <see cref="Location" />. The compiler
    ///     only skips unchanged systems if it can compare the results.
    /// </summary>
    private record struct Result
    {
        public string Name { get; set; }
        public string Source { get; set; }
        public string? Error { get; set; }
        public string Path { get; set; }
        public TextSpan Span { get; set; }
        public LinePositionSpan Lines { get; set; }
    }
}
