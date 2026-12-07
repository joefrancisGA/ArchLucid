using ArchLucid.Contracts.Analysis;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Analysis;

namespace ArchLucid.Application.Tests.Analysis;

/// <summary>
/// FND-116 mounted export negative controls: sealed historical replay rows keep authority holds that block finalize/commit paths.
/// </summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class Fnd116MountedExportConflictGateTests
{
    private static readonly DateTime HistoricalAsOf = new(2026, 11, 27, 14, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Sealed_historical_merge_conflict_blocks_commit_and_keeps_evidence_conflict_reason()
    {
        FindingsSnapshot snapshot = new()
        {
            CreatedUtc = HistoricalAsOf,
            GenerationStatus = FindingsSnapshotGenerationStatus.Complete,
            Findings =
            [
                new Finding
                {
                    FindingId = "historical-merge-conflict",
                    FindingType = AuthorityAnalysisCoverage.MergeConflictFindingType,
                    Category = "Security",
                    Severity = FindingSeverity.Critical,
                    HumanReviewStatus = FindingHumanReviewStatus.Approved,
                },
            ],
        };

        AnalysisCoverageSummary coverage = AuthorityAnalysisCoverage.Evaluate(snapshot);

        Assert.Equal("historical", coverage.Freshness);
        Assert.True(AuthorityAnalysisCoverage.HasUnresolvedEvidenceConflict(snapshot));
        Assert.True(AuthorityAnalysisCoverage.HasCommitBlockingFailures(snapshot));
        Assert.Contains(AuthorityAnalysisCoverage.EvidenceConflictReasonCode, coverage.ReasonCodes);
        Assert.False(coverage.CanAssertAbsence);
    }

    [Fact]
    public void Commit_blocking_engine_failure_conflict_blocks_commit_and_keeps_evidence_conflict_reason()
    {
        FindingsSnapshot snapshot = new()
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
            EngineFailures =
            [
                new FindingEngineFailure
                {
                    EngineType = "finding-merge-conflict",
                    Category = "Cost",
                    ExceptionType = "FindingMergeConflict",
                    ErrorMessage = "Competing cost evidence.",
                },
            ],
        };

        AnalysisCoverageSummary coverage = AuthorityAnalysisCoverage.Evaluate(snapshot);

        Assert.True(AuthorityAnalysisCoverage.HasUnresolvedEvidenceConflict(snapshot));
        Assert.True(AuthorityAnalysisCoverage.HasCommitBlockingFailures(snapshot));
        Assert.Contains(AuthorityAnalysisCoverage.EvidenceConflictReasonCode, coverage.ReasonCodes);
        Assert.False(coverage.CanAssertAbsence);
    }
}