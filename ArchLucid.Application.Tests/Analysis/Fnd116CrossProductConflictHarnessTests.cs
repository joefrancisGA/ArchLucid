using ArchLucid.Application.Tests.InfraEvidence.SyntheticAzureWorlds;
using ArchLucid.Contracts.Analysis;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Analysis;
using ArchLucid.Decisioning.Services;

namespace ArchLucid.Application.Tests.Analysis;

/// <summary>
/// FND-116 first cross-product harness: SecureNow synthetic worlds and Architecture finding-merge
/// conflicts share the same authority hold reason and never claim absence while unresolved.
/// </summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class Fnd116CrossProductConflictHarnessTests
{
    [Fact]
    public void SecureNow_synthetic_and_Architecture_merge_conflicts_share_unresolved_evidence_hold()
    {
        FindingsSnapshot secureNow = BuildSecureNowSyntheticConflictSnapshot();
        FindingsSnapshot architecture = BuildArchitectureFindingMergeConflictSnapshot();

        AnalysisCoverageSummary secureNowCoverage = AuthorityAnalysisCoverage.Evaluate(secureNow);
        AnalysisCoverageSummary architectureCoverage = AuthorityAnalysisCoverage.Evaluate(architecture);

        Assert.False(secureNowCoverage.CanAssertAbsence);
        Assert.False(architectureCoverage.CanAssertAbsence);
        Assert.Contains(AuthorityAnalysisCoverage.EvidenceConflictReasonCode, secureNowCoverage.ReasonCodes);
        Assert.Contains(AuthorityAnalysisCoverage.EvidenceConflictReasonCode, architectureCoverage.ReasonCodes);
        Assert.True(AuthorityAnalysisCoverage.HasCommitBlockingFailures(secureNow));
        Assert.True(AuthorityAnalysisCoverage.HasCommitBlockingFailures(architecture));
        Assert.Equal(secureNowCoverage.ReasonCodes.Contains(AuthorityAnalysisCoverage.EvidenceConflictReasonCode),
            architectureCoverage.ReasonCodes.Contains(AuthorityAnalysisCoverage.EvidenceConflictReasonCode));
    }

    [Fact]
    public void Architecture_AcceptPrimary_clears_hold_while_unresolved_SecureNow_conflict_stays_blocked()
    {
        FindingsSnapshot architectureResolved = new()
        {
            GenerationStatus = FindingsSnapshotGenerationStatus.Complete,
            Findings =
            [
                new Finding
                {
                    FindingId = "resolved-merge",
                    FindingType = AuthorityAnalysisCoverage.ResolvedMergeConflictFindingType,
                    Category = "Security",
                    Severity = FindingSeverity.Critical,
                    Properties =
                    {
                        [AuthorityAnalysisCoverage.MergeConflictResolutionActionProperty] =
                            nameof(FindingMergeConflictResolutionAction.AcceptPrimary),
                    },
                },
            ],
        };

        FindingsSnapshot secureNowUnresolved = BuildSecureNowSyntheticConflictSnapshot();

        Assert.False(AuthorityAnalysisCoverage.HasCommitBlockingFailures(architectureResolved));
        Assert.True(AuthorityAnalysisCoverage.HasCommitBlockingFailures(secureNowUnresolved));
        Assert.Contains(
            AuthorityAnalysisCoverage.EvidenceConflictReasonCode,
            AuthorityAnalysisCoverage.Evaluate(secureNowUnresolved).ReasonCodes);
    }

    private static FindingsSnapshot BuildSecureNowSyntheticConflictSnapshot()
    {
        var world = SyntheticAzureWorldCatalog.PublicExposureVsPrivateEndpoint();
        var paths = world.Materialize(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var (path, hops) = paths.Single(x => x.Path.PathId == SyntheticAzureWorldCatalog.PublicPathId);
        string reference = hops[0].EvidenceReference
            ?? throw new InvalidOperationException("Fixture evidence is missing.");
        var snapshot = new FindingsSnapshot { GenerationStatus = FindingsSnapshotGenerationStatus.Complete };

        FindingsSnapshotAuthorityMerger.MergeAdditionalFindings(
            snapshot,
            [
                Report("observed", "a-source", "Observed public route.", FindingSeverity.Info, path.PathId, reference),
                Report(
                    "independent",
                    "b-source",
                    "Independent observation reports no public route.",
                    FindingSeverity.Critical,
                    path.PathId,
                    reference),
            ],
            TimeProvider.System);

        return snapshot;
    }

    private static FindingsSnapshot BuildArchitectureFindingMergeConflictSnapshot() =>
        new()
        {
            GenerationStatus = FindingsSnapshotGenerationStatus.Complete,
            Findings =
            [
                new Finding
                {
                    FindingId = "arch-merge-conflict",
                    FindingType = AuthorityAnalysisCoverage.MergeConflictFindingType,
                    Category = "Security",
                    Severity = FindingSeverity.Critical,
                    HumanReviewStatus = FindingHumanReviewStatus.Approved,
                },
            ],
        };

    private static Finding Report(
        string id,
        string engine,
        string rationale,
        FindingSeverity severity,
        Guid pathId,
        string reference) =>
        new()
        {
            FindingId = id,
            FindingType = "SyntheticPathObservation",
            Category = "Network",
            EngineType = engine,
            PolicyRuleId = "synthetic-network-observation",
            Title = "Scoped synthetic path observation",
            Rationale = rationale,
            Severity = severity,
            RelatedNodeIds = [pathId.ToString("D")],
            EvidenceRefs = [reference],
        };
}
