using FluentAssertions;

namespace ArchLucid.Architecture.Tests;

/// <summary>
///     WS-14 degraded finding-engine coverage: Working seats block finalize on the server via
///     <c>CareerArtifactCompletenessValidator</c>; the UI scorecard uses
///     <c>blockDegradedFindingCoverageOnWorking</c> (wired from <c>buyerPolishedArtifactTable !== true</c>).
/// </summary>
[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class DegradedFindingCoverageWorkingDeskPolicyArchitectureTests
{
    private static readonly string RepoRoot = FindRepoRoot();

    [Fact]
    public void Server_blocks_degraded_coverage_on_working_desk_finalize_only()
    {
        string validator = ArchitectureSourceProbe.ReadCsTypeFamily("ArchLucid.Decisioning/CareerArtifacts/CareerArtifactCompletenessValidator.cs");

        validator.Should().Contain("if (!input.WorkingDesk || input.ArtifactKind != CareerArtifactKind.Finalize || !input.DegradedFindingCoverage)");
        validator.Should().Contain("DegradedFindingCoverageCode");
        validator.Should().Contain("FormatDegradedFindingCoverageBlockedReason");
    }

    [Fact]
    public void Finalize_readiness_resolves_working_desk_from_actor_id()
    {
        string readiness = ArchitectureSourceProbe.ReadCsTypeFamily("ArchLucid.Application/Governance/FinalizeReadinessService.cs");

        readiness.Should().Contain("IsWorkingDeskAsync(_actorContext.GetActorId()");
        readiness.Should().NotContain("IsWorkingDeskAsync(_actorContext.GetActor(),");
    }

    [Fact]
    public void Orchestrator_passes_working_desk_and_degraded_coverage_into_finalize_completeness_input()
    {
        string orchestrator = ArchitectureSourceProbe.ReadCsTypeFamily("ArchLucid.Application/Runs/Orchestration/AuthorityDrivenArchitectureRunCommitOrchestrator.cs");

        orchestrator.Should().Contain("IsWorkingDeskAsync");
        orchestrator.Should().Contain("GetActorId()");
        orchestrator.Should().NotContain("IsWorkingDeskAsync(actor,");
        orchestrator.Should().Contain("RunFindingCoverageProjection.Build");
        orchestrator.Should().Contain("MapForFinalize");
        orchestrator.Should().Contain("degradedFindingCoverage");
        // Stable substring: enforce actor-id resolution without pinning field name formatting.
        orchestrator.Should().Contain("GetActorId(");
    }

    [Fact]
    public void Authority_commit_persistence_resolves_working_desk_from_actor_id()
    {
        string persistence = ArchitectureSourceProbe.ReadCsTypeFamily(
            "ArchLucid.Application/Runs/Orchestration/Commit/AuthorityCommitPersistenceStage.cs");

        persistence.Should().Contain("IsWorkingDeskAsync(actorId,");
        persistence.Should().NotContain("IsWorkingDeskAsync(actor,");
        persistence.Should().Contain("string actorId");
    }

    [Fact]
    public void Ui_scorecard_wires_working_desk_degraded_block_via_buyer_polished_inverse()
    {
        string doThisNext = File.ReadAllText(
            Path.Combine(
                RepoRoot,
                "archlucid-ui",
                "src",
                "app",
                "(operator)",
                "architecture",
                "reviews",
                "[reviewId]",
                "_sections",
                "RunDetailReviewPackageDoThisNextResolved.tsx"));

        doThisNext.Should().Contain("blockDegradedFindingCoverageOnWorking: props.buyerPolishedArtifactTable !== true");
        doThisNext.Should().Contain("degradedFindingCoverage: props.degradedFindingCoverage");
    }

    private static string FindRepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);

        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "ArchLucid.sln")))
                return dir.FullName;

            dir = dir.Parent;
        }

        throw new InvalidOperationException("Could not locate repo root (ArchLucid.sln).");
    }
}
