using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using Xunit;

namespace ArchLucid.Application.Tests;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class AuthorizedDependencyEvidenceAssessmentTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly Uri Source = new("https://github.com/advisories/GHSA-example");

    private static VerifiedDependencyCatalog Catalog() => new("catalog-historical", Now, Now.AddDays(1),
    [
        new("npm", "left-pad", "1.2.3", "GHSA-PRIMARY", Source, Now.AddDays(-2), Now.AddDays(1),
            ["ghsa-alias", "CVE-2026-0001"]),
    ],
        new HashSet<string>(StringComparer.Ordinal) { "npm" });

    [Fact]
    public void HistoricalCiLockfileAndSbomDedupesAdvisoryAliases()
    {
        const string lockfile = """
            {"lockfileVersion":3,"packages":{"node_modules/left-pad":{"version":"1.2.3"}}}
            """;
        const string sbom = """
            {"bomFormat":"CycloneDX","components":[{"purl":"pkg:npm/left-pad@1.2.3","version":"1.2.3"}]}
            """;
        var artifacts = new DependencyEvidenceArtifact[]
        {
            new(DependencyEvidenceArtifactKind.NpmPackageLock, lockfile, "ci-run-99", Now.AddDays(-14)),
            new(DependencyEvidenceArtifactKind.CycloneDxSbom, sbom, "ci-run-99", Now.AddDays(-14)),
        };
        var result = DependencyEvidenceAssessment.AssessAuthorizedArtifacts(artifacts, Catalog(), Now);
        Assert.True(result.CatalogCurrent);
        Assert.Single(result.Findings);
        var affected = Assert.Single(result.ActionableFindings);
        Assert.Equal("GHSA-PRIMARY", Assert.Single(affected.AdvisoryIds));
        var summary = Assert.Single(MaliciousDependencyFindingPresenter.Summarize(affected));
        Assert.DoesNotContain("registry.npmjs.org", summary);
        Assert.Contains("GHSA-PRIMARY", summary);
    }
}
