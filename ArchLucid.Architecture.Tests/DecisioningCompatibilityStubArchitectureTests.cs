using System.Reflection;
using System.Text.RegularExpressions;

using FluentAssertions;

using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace ArchLucid.Architecture.Tests;

/// <summary>
///     Improvement #21 / Batch G: compatibility stubs in <c>ArchLucid.Decisioning</c> must stay on the
///     documented allowlist and inherit canonical Core ports only.
/// </summary>
[Trait("Category", "Architecture")]
[Trait("Suite", "Core")]
public sealed class DecisioningCompatibilityStubArchitectureTests
{
    private static readonly Regex CompatibilityStubMarker = new(
        "Compatibility stub",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    [Fact]
    public void Decisioning_compatibility_stub_files_must_match_allowlist()
    {
        string root = ArchitectureConstraintRepositoryPaths.RepositoryRoot;
        string decisioningRoot = Path.Combine(root, "ArchLucid.Decisioning");

        HashSet<string> discovered = DiscoverCompatibilityStubRelativePaths(decisioningRoot, root);
        HashSet<string> allowlisted = ArchitectureConstraintCompatibilityStubCatalog.DecisioningStubs
            .Select(static entry => entry.RelativeSourcePath.Replace('\\', '/'))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        discovered.Should().BeEquivalentTo(
            allowlisted,
            because:
            "every Decisioning compatibility stub must be allowlisted in ArchitectureConstraintCompatibilityStubCatalog "
            + "and no undocumented stubs may be added.");
    }

    [Fact]
    public void Decisioning_compatibility_stub_allowlist_files_must_exist_on_disk()
    {
        string root = ArchitectureConstraintRepositoryPaths.RepositoryRoot;

        foreach (ArchitectureConstraintCompatibilityStubEntry entry in ArchitectureConstraintCompatibilityStubCatalog.DecisioningStubs)
        {
            string fullPath = Path.Combine(root, entry.RelativeSourcePath.Replace('/', Path.DirectorySeparatorChar));

            File.Exists(fullPath).Should().BeTrue(
                because: "allowlisted stub {0} must exist at {1}",
                entry.StubInterfaceName,
                entry.RelativeSourcePath);
        }
    }

    [Fact]
    public void Decisioning_compatibility_stubs_must_inherit_canonical_port()
    {
        Assembly decisioning = typeof(ArchLucid.Decisioning.Alerts.AlertEvaluator).Assembly;

        foreach (ArchitectureConstraintCompatibilityStubEntry entry in ArchitectureConstraintCompatibilityStubCatalog.DecisioningStubs)
        {
            Type? stubType = decisioning.GetType(
                InferDecisioningStubTypeName(entry.RelativeSourcePath, entry.StubInterfaceName),
                throwOnError: false,
                ignoreCase: false);

            stubType.Should().NotBeNull(
                because: "allowlisted stub interface {0} must be loadable from Decisioning",
                entry.StubInterfaceName);

            stubType!.IsInterface.Should().BeTrue(
                because: "{0} must remain an interface forwarding to the canonical port",
                entry.StubInterfaceName);

            Type canonicalType = Type.GetType($"{entry.CanonicalTypeFullName}, ArchLucid.Core", throwOnError: true)!;

            stubType.GetInterfaces().Should().Contain(
                canonicalType,
                because: "{0} must inherit {1} so Decisioning callers resolve the same contract",
                entry.StubInterfaceName,
                entry.CanonicalTypeFullName);
        }
    }

    [Fact]
    public void Decisioning_compatibility_stubs_must_not_add_undocumented_members()
    {
        foreach (ArchitectureConstraintCompatibilityStubEntry entry in ArchitectureConstraintCompatibilityStubCatalog.DecisioningStubs)
        {
            string root = ArchitectureConstraintRepositoryPaths.RepositoryRoot;
            string fullPath = Path.Combine(root, entry.RelativeSourcePath.Replace('/', Path.DirectorySeparatorChar));
            string text = ArchitectureSourceProbe.ReadPathWithPartials(fullPath);

            text.Should().Contain(
                "Compatibility stub",
                because: "{0} must document that it is a compatibility stub",
                entry.StubInterfaceName);

            bool declaresDecisioningSpecificMember = DeclaresDecisioningSpecificInterfaceMember(text);

            if (entry.AllowsLegacyTypeBridge)
            {
                declaresDecisioningSpecificMember.Should().BeTrue(
                    because: "{0} is allowlisted as a legacy type bridge and must expose Decisioning-specific members",
                    entry.StubInterfaceName);
            }
            else
            {
                declaresDecisioningSpecificMember.Should().BeFalse(
                    because: "{0} must be a pure alias; only allowlisted bridging stubs may declare extra members",
                    entry.StubInterfaceName);
            }
        }
    }

    [Fact]
    public void Mounted_api_fixtures_must_not_register_pure_compatibility_aliases_as_service_keys()
    {
        string root = ArchitectureConstraintRepositoryPaths.RepositoryRoot;
        var aliases = ArchitectureConstraintCompatibilityStubCatalog.DecisioningStubs
            .Where(entry => !entry.AllowsLegacyTypeBridge)
            .Select(entry => InferDecisioningStubTypeName(entry.RelativeSourcePath, entry.StubInterfaceName))
            .ToHashSet(StringComparer.Ordinal);
        List<string> violations = [];

        foreach (string path in Directory.EnumerateFiles(Path.Combine(root, "ArchLucid.Api.Tests"), "*.cs", SearchOption.AllDirectories))
        {
            string relative = Path.GetRelativePath(root, path).Replace('\\', '/');

            if (relative.Contains("/obj/", StringComparison.Ordinal) || relative.Contains("/bin/", StringComparison.Ordinal))
                continue;

            var syntax = CSharpSyntaxTree.ParseText(File.ReadAllText(path)).GetRoot();

            foreach (GenericNameSyntax registration in syntax.DescendantNodes().OfType<GenericNameSyntax>())
            {
                if (registration.Identifier.ValueText is not ("AddSingleton" or "AddScoped" or "AddTransient"
                    or "TryAddSingleton" or "TryAddScoped" or "TryAddTransient" or "Singleton" or "Scoped" or "Transient"))
                    continue;

                string serviceKey = registration.TypeArgumentList.Arguments[0].ToString().Replace("global::", "", StringComparison.Ordinal);
                var matchingAlias = syntax.DescendantNodes().OfType<UsingDirectiveSyntax>()
                    .FirstOrDefault(d => d.Alias?.Name.Identifier.ValueText == serviceKey);
                string resolved = matchingAlias?.Name?.ToString().Replace("global::", "", StringComparison.Ordinal) ?? serviceKey;

                if (aliases.Contains(resolved))
                    violations.Add($"{relative}:{registration.GetLocation().GetLineSpan().StartLinePosition.Line + 1}: {resolved}");
            }
        }

        violations.Should().BeEmpty("mounted fixtures must override the canonical Core service key, not its compatibility alias");
    }

    private static bool DeclaresDecisioningSpecificInterfaceMember(string sourceText)
    {
        foreach (string line in sourceText.Split('\n'))
        {
            string trimmed = line.Trim();

            if (trimmed.StartsWith("//", StringComparison.Ordinal)
                || trimmed.StartsWith("///", StringComparison.Ordinal)
                || trimmed.StartsWith('*')
                || trimmed.StartsWith("public interface", StringComparison.Ordinal)
                || trimmed.StartsWith("}", StringComparison.Ordinal)
                || trimmed.StartsWith("{", StringComparison.Ordinal))
            {
                continue;
            }

            // Explicit interface implementation lines are expected on bridging stubs only.
            if (trimmed.Contains("ArchLucid.Core.", StringComparison.Ordinal)
                && trimmed.Contains('.', StringComparison.Ordinal))
            {
                continue;
            }

            if (trimmed.Contains('(') && trimmed.EndsWith(";", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static HashSet<string> DiscoverCompatibilityStubRelativePaths(string decisioningRoot, string repositoryRoot)
    {
        HashSet<string> discovered = new(StringComparer.OrdinalIgnoreCase);

        foreach (string path in Directory.EnumerateFiles(decisioningRoot, "*.cs", SearchOption.AllDirectories))
        {
            if (path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                || path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            {
                continue;
            }

            string text = ArchitectureSourceProbe.ReadPathWithPartials(path);

            if (!CompatibilityStubMarker.IsMatch(text))
            {
                continue;
            }

            string relative = Path.GetRelativePath(repositoryRoot, path).Replace('\\', '/');
            discovered.Add(relative);
        }

        return discovered;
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
}
