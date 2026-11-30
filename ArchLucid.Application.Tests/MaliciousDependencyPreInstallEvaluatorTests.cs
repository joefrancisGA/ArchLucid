using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using Xunit;

namespace ArchLucid.Application.Tests;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class MaliciousDependencyPreInstallEvaluatorTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 0, 0, 0, TimeSpan.Zero);

    private static MaliciousDependencyActionableFinding Finding() => new(
        "npm",
        "left-pad",
        "1.2.3",
        DependencyEvidenceKind.Resolved,
        DependencyMatchState.Affected,
        ["GHSA-1"],
        "evidence",
        Now);

    [Fact]
    public void Block_mode_blocks_verified_malicious_versions()
    {
        AuthorizedDependencyAssessmentResult assessment = new(true, true, [Finding()], []);
        MaliciousDependencyPreInstallGateResult result =
            MaliciousDependencyPreInstallEvaluator.Evaluate(assessment, MaliciousDependencyInstallPolicyMode.Block, Now, null);
        Assert.Equal(MaliciousDependencyInstallPolicyMode.Block, result.Mode);
        Assert.Equal("Block", Assert.Single(result.Decisions).Decision);
    }

    [Fact]
    public void Reviewed_exception_allows_blocked_version()
    {
        AuthorizedDependencyAssessmentResult assessment = new(true, true, [Finding()], []);
        MaliciousDependencyInstallPolicyException exception = new("npm", "left-pad", "1.2.3", Now.AddDays(1), "owner");
        MaliciousDependencyPreInstallGateResult result = MaliciousDependencyPreInstallEvaluator.Evaluate(
            assessment, MaliciousDependencyInstallPolicyMode.Block, Now, [exception]);
        Assert.Equal("Allow", Assert.Single(result.Decisions).Decision);
    }
}
