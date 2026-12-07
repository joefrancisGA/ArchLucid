using System.Collections.Immutable;
using System.Text;

using Microsoft.Extensions.DependencyInjection;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace ArchLucid.Architecture.Tests;

/// <summary>
///     Detects test/fixture DI registrations that use pure <c>ArchLucid.Decisioning</c> compatibility aliases
///     as service keys instead of canonical <c>ArchLucid.Core</c> ports (regression guard for PR #9800).
/// </summary>
internal static class DecisioningCompatibilityStubDiRegistrationScanner
{
    private static readonly string[] FixtureScanRoots =
    [
        "ArchLucid.Api.Tests",
        "ArchLucid.Application.Tests",
        "ArchLucid.Host.Composition.Tests",
        "ArchLucid.Persistence.Tests",
        "ArchLucid.Decisioning.Tests",
        "ArchLucid.TestSupport",
    ];

    private static readonly HashSet<string> RegistrationMethodNames = new(StringComparer.Ordinal)
    {
        "AddSingleton",
        "AddScoped",
        "AddTransient",
        "TryAddSingleton",
        "TryAddScoped",
        "TryAddTransient",
        "Replace",
    };

    private static readonly HashSet<string> ServiceDescriptorFactoryMethods = new(StringComparer.Ordinal)
    {
        "Singleton",
        "Scoped",
        "Transient",
    };

    private static readonly ImmutableHashSet<string> PureAliasFullNames =
        ArchitectureConstraintCompatibilityStubCatalog.DecisioningStubs
            .Where(entry => !entry.AllowsLegacyTypeBridge)
            .Select(entry => InferDecisioningStubTypeName(entry.RelativeSourcePath, entry.StubInterfaceName))
            .ToImmutableHashSet(StringComparer.Ordinal);

    internal readonly record struct Violation(string RelativePath, int Line, string ResolvedServiceType);

    internal static IReadOnlyList<Violation> ScanRepository(string repositoryRoot)
    {
        List<Violation> violations = [];

        foreach (string relativeRoot in FixtureScanRoots)
        {
            string directory = Path.Combine(repositoryRoot, relativeRoot);

            if (!Directory.Exists(directory))
            {
                continue;
            }

            foreach (string absolutePath in Directory.EnumerateFiles(directory, "*.cs", SearchOption.AllDirectories))
            {
                if (absolutePath.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                    || absolutePath.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
                {
                    continue;
                }

                string relativePath = Path.GetRelativePath(repositoryRoot, absolutePath).Replace('\\', '/');
                string text = File.ReadAllText(absolutePath, Encoding.UTF8);
                violations.AddRange(ScanSource(text, relativePath, absolutePath, useSemanticAnalysis: false));
            }
        }

        return Deduplicate(violations);
    }

    internal static IReadOnlyList<Violation> ScanSource(
        string source,
        string relativePath = "snippet.cs",
        string? absolutePath = null,
        bool useSemanticAnalysis = true)
    {
        SyntaxTree tree = CSharpSyntaxTree.ParseText(source, path: absolutePath ?? relativePath);
        CompilationUnitSyntax root = tree.GetCompilationUnitRoot();
        SemanticModel? semanticModel = useSemanticAnalysis ? CreateSemanticModel(tree) : null;
        UsingContext usings = UsingContext.From(root);

        List<Violation> violations = [];

        foreach (SyntaxNode node in root.DescendantNodes())
        {
            foreach (TypeSyntax serviceType in ExtractRegisteredServiceTypes(node))
            {
                string? resolved = ResolveServiceType(serviceType, semanticModel, usings);

                if (resolved is null || !PureAliasFullNames.Contains(resolved))
                {
                    continue;
                }

                int line = serviceType.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                violations.Add(new Violation(relativePath, line, resolved));
            }
        }

        return Deduplicate(violations);
    }

    private static List<Violation> Deduplicate(List<Violation> violations)
    {
        return violations
            .Distinct()
            .OrderBy(static violation => violation.RelativePath, StringComparer.Ordinal)
            .ThenBy(static violation => violation.Line)
            .ToList();
    }

    private static SemanticModel CreateSemanticModel(SyntaxTree tree)
    {
        IEnumerable<MetadataReference> references =
        [
            MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(IServiceCollection).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(ArchLucid.Core.Persistence.Ports.IFindingsOrchestrator).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(ArchLucid.Decisioning.Interfaces.IFindingsOrchestrator).Assembly.Location),
        ];

        CSharpCompilation compilation = CSharpCompilation.Create(
            "DecisioningCompatibilityStubDiRegistrationScan",
            [tree],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        return compilation.GetSemanticModel(tree);
    }

    private static IEnumerable<TypeSyntax> ExtractRegisteredServiceTypes(SyntaxNode node)
    {
        if (node is InvocationExpressionSyntax invocation)
        {
            foreach (TypeSyntax typeSyntax in ExtractServiceTypesFromInvocation(invocation))
            {
                yield return typeSyntax;
            }
        }

        if (node is ObjectCreationExpressionSyntax { Type: GenericNameSyntax genericName } creation
            && genericName.Identifier.ValueText == "ServiceDescriptor")
        {
            foreach (TypeSyntax argument in genericName.TypeArgumentList.Arguments)
            {
                yield return argument;
            }
        }
    }

    private static IEnumerable<TypeSyntax> ExtractServiceTypesFromInvocation(InvocationExpressionSyntax invocation)
    {
        string? methodName = GetInvokedMethodName(invocation.Expression);

        if (methodName is null)
        {
            yield break;
        }

        if (methodName is not null
            && ServiceDescriptorFactoryMethods.Contains(methodName)
            && invocation.Expression is MemberAccessExpressionSyntax
            {
                Expression: IdentifierNameSyntax { Identifier.ValueText: "ServiceDescriptor" },
                Name: GenericNameSyntax serviceDescriptorGeneric,
            })
        {
            if (serviceDescriptorGeneric.TypeArgumentList.Arguments.Count > 0)
            {
                yield return serviceDescriptorGeneric.TypeArgumentList.Arguments[0];
            }

            yield break;
        }

        if (methodName is null || !RegistrationMethodNames.Contains(methodName))
        {
            yield break;
        }

        if (invocation.Expression is MemberAccessExpressionSyntax { Name: GenericNameSyntax registrationGeneric })
        {
            if (registrationGeneric.TypeArgumentList.Arguments.Count > 0)
            {
                yield return registrationGeneric.TypeArgumentList.Arguments[0];
            }

            yield break;
        }

        if (methodName == "Replace" && invocation.ArgumentList.Arguments.Count > 0)
        {
            ExpressionSyntax argument = invocation.ArgumentList.Arguments[0].Expression;

            if (argument is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name: GenericNameSyntax replaceGeneric } })
            {
                if (replaceGeneric.TypeArgumentList.Arguments.Count > 0)
                {
                    yield return replaceGeneric.TypeArgumentList.Arguments[0];
                }
            }
        }

        foreach (ArgumentSyntax argument in invocation.ArgumentList.Arguments)
        {
            if (argument.Expression is TypeOfExpressionSyntax typeOf)
            {
                yield return typeOf.Type;
            }
        }
    }

    private static string? GetInvokedMethodName(ExpressionSyntax expression)
    {
        return expression switch
        {
            GenericNameSyntax genericName => genericName.Identifier.ValueText,
            MemberAccessExpressionSyntax { Name: GenericNameSyntax genericMember } => genericMember.Identifier.ValueText,
            MemberAccessExpressionSyntax { Name: IdentifierNameSyntax identifier } => identifier.Identifier.ValueText,
            IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
            _ => null,
        };
    }

    private static string? ResolveServiceType(TypeSyntax typeSyntax, SemanticModel? semanticModel, UsingContext usings)
    {
        if (semanticModel is not null)
        {
            SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(typeSyntax);

            if (symbolInfo.Symbol is INamedTypeSymbol namedType)
            {
                return NormalizeFullName(namedType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));
            }
        }

        string text = typeSyntax.ToString().Replace("global::", "", StringComparison.Ordinal);

        if (usings.TypeAliases.TryGetValue(text, out string? aliasTarget))
        {
            return NormalizeFullName(aliasTarget);
        }

        if (typeSyntax is QualifiedNameSyntax qualifiedName)
        {
            string left = qualifiedName.Left.ToString().Replace("global::", "", StringComparison.Ordinal);

            if (usings.TypeAliases.TryGetValue(left, out string? namespaceAlias))
            {
                return NormalizeFullName($"{namespaceAlias}.{qualifiedName.Right}");
            }
        }

        if (text.Contains('.', StringComparison.Ordinal))
        {
            return NormalizeFullName(text);
        }

        if (usings.ImportedNamespaces.Count > 0)
        {
            foreach (string importedNamespace in usings.ImportedNamespaces)
            {
                string candidate = $"{importedNamespace}.{text}";

                if (PureAliasFullNames.Contains(candidate))
                {
                    return candidate;
                }
            }
        }

        return null;
    }

    private static string NormalizeFullName(string fullName)
    {
        return fullName.Replace("global::", "", StringComparison.Ordinal).Trim();
    }

    private static string InferDecisioningStubTypeName(string relativeSourcePath, string stubInterfaceName)
    {
        string normalized = relativeSourcePath.Replace('\\', '/');
        int decisioningIndex = normalized.IndexOf("ArchLucid.Decisioning/", StringComparison.Ordinal);

        if (decisioningIndex < 0)
        {
            return stubInterfaceName;
        }

        string suffix = normalized[(decisioningIndex + "ArchLucid.Decisioning/".Length)..];
        string namespaceSuffix = suffix[..suffix.LastIndexOf('/')].Replace('/', '.');
        return $"ArchLucid.Decisioning.{namespaceSuffix}.{stubInterfaceName}";
    }

    private sealed class UsingContext
    {
        internal HashSet<string> ImportedNamespaces { get; } = new(StringComparer.Ordinal);

        internal Dictionary<string, string> TypeAliases { get; } = new(StringComparer.Ordinal);

        internal static UsingContext From(CompilationUnitSyntax root)
        {
            UsingContext context = new();

            foreach (UsingDirectiveSyntax directive in root.Usings)
            {
                if (directive.Alias is not null && directive.Name is not null)
                {
                    context.TypeAliases[directive.Alias.Name.Identifier.ValueText] =
                        directive.Name.ToString().Replace("global::", "", StringComparison.Ordinal);

                    continue;
                }

                if (directive.Name is null)
                {
                    continue;
                }

                context.ImportedNamespaces.Add(directive.Name.ToString().Replace("global::", "", StringComparison.Ordinal));
            }

            return context;
        }
    }
}