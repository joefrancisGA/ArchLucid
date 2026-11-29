using ArchLucid.Application.Tests.InfraEvidence.SyntheticAzureWorlds;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Analysis;
using ArchLucid.Decisioning.Services;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class Fnd116SecureNowSyntheticConflictTests
{
    [Theory]
    [InlineData("Observed public route.", "Independent observation reports no public route.")]
    [InlineData("Observed no public route.", "Independent observation reports an active public route.")]
    public void Shared_authority_gate_holds_both_directions_of_a_recorded_synthetic_conflict(
        string firstReport, string secondReport)
    {
        var world = SyntheticAzureWorldCatalog.PublicExposureVsPrivateEndpoint();
        var paths = world.Materialize(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var (path, hops) = paths.Single(x => x.Path.PathId == SyntheticAzureWorldCatalog.PublicPathId);
        string reference = hops[0].EvidenceReference ?? throw new InvalidOperationException("Fixture evidence is missing.");
        var snapshot = new FindingsSnapshot { GenerationStatus = FindingsSnapshotGenerationStatus.Complete };

        // These are already-recorded competing reports, not proof of reachability and not a live probe.
        FindingsSnapshotAuthorityMerger.MergeAdditionalFindings(snapshot,
            [
                Report("observed", "a-source", firstReport, FindingSeverity.Info),
                Report("independent", "b-source", secondReport, FindingSeverity.Critical),
            ], TimeProvider.System);

        Assert.True(AuthorityAnalysisCoverage.HasCommitBlockingFailures(snapshot));
        Assert.False(AuthorityAnalysisCoverage.Evaluate(snapshot).CanAssertAbsence);
        Assert.Contains(snapshot.Findings, finding => finding.FindingType == "FindingMergeConflict");

        Finding Report(string id, string engine, string rationale, FindingSeverity severity) => new()
        {
            FindingId = id,
            FindingType = "SyntheticPathObservation",
            Category = "Network",
            EngineType = engine,
            PolicyRuleId = "synthetic-network-observation",
            Title = "Scoped synthetic path observation",
            Rationale = rationale,
            Severity = severity,
            RelatedNodeIds = [path.PathId.ToString("D")],
            EvidenceRefs = [reference],
        };
    }
}
