using System.Collections.Immutable;
using System.Text.RegularExpressions;

namespace ArchLucid.Architecture.Tests;

/// <summary>
///     Api.Tests globally imports <c>ArchLucid.Decisioning.Interfaces</c>. Importing
///     <c>ArchLucid.Core.Persistence.Ports</c> and using bare <c>IFindingsOrchestrator</c> causes CS0104.
/// </summary>
internal static class DecisioningCompatibilityStubAmbiguousOrchestratorReferenceScanner
{
    private static readonly Regex NamespaceImportPorts = new(
        @"^\s*using\s+(?:global::)?ArchLucid\.Core\.Persistence\.Ports\s*;\s*(?://.*)?$",
        RegexOptions.Multiline | RegexOptions.Compiled);

    private static readonly Regex CanonicalPortAliasImport = new(
        @"^\s*using\s+IFindingsOrchestrator\s*=\s*(?:global::)?ArchLucid\.Core\.Persistence\.Ports\.IFindingsOrchestrator\s*;\s*(?://.*)?$",
        RegexOptions.Multiline | RegexOptions.Compiled);

    private static readonly Regex BareOrchestratorReference = new(
        @"(?<!ArchLucid\.Core\.Persistence\.Ports\.)(?<!global::ArchLucid\.Core\.Persistence\.Ports\.)(?<![\w.])IFindingsOrchestrator\b",
        RegexOptions.Compiled);

    internal readonly record struct Violation(string RelativePath, int Line, string Snippet);

    internal static IReadOnlyList<Violation> ScanApiTestsProject(string repositoryRoot)
    {
        string apiTestsRoot = Path.Combine(repositoryRoot, "ArchLucid.Api.Tests");
        List<Violation> violations = [];

        foreach (string path in Directory.EnumerateFiles(apiTestsRoot, "*.cs", SearchOption.AllDirectories))
        {
            if (IsBuildArtifactPath(path))
            {
                continue;
            }

            string relative = Path.GetRelativePath(repositoryRoot, path).Replace('\\', '/');
            string source = File.ReadAllText(path);

            if (!NamespaceImportPorts.IsMatch(source))
            {
                continue;
            }

            if (CanonicalPortAliasImport.IsMatch(source))
            {
                continue;
            }

            Match match = BareOrchestratorReference.Match(source);

            if (!match.Success)
            {
                continue;
            }

            int line = 1 + source.AsSpan(0, match.Index).Count('\n');
            string snippet = SnippetLine(source, line);
            violations.Add(new Violation(relative, line, snippet));
        }

        return violations.ToImmutableArray();
    }

    private static bool IsBuildArtifactPath(string path) =>
        path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
        || path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal);

    private static string SnippetLine(string source, int line)
    {
        string[] lines = source.Split('\n');

        if (line < 1 || line > lines.Length)
        {
            return string.Empty;
        }

        return lines[line - 1].Trim();
    }
}