using System.Text.Json;

using ArchLucid.Contracts.Analysis;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Analysis;
using ArchLucid.Persistence.Queries;

namespace ArchLucid.Application.Tests.Analysis;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class Fnd116EvidenceConflictAuthorityTests
{
    [Theory]
    [InlineData("Cost", FindingSeverity.Info, false)]
    [InlineData("Security", FindingSeverity.Critical, true)]
    public void Persisted_unresolved_conflict_cannot_turn_into_complete_coverage(
        string category, FindingSeverity severity, bool muted)
    {
        // A triage-only historical projection may not include the companion engine failure.
        var original = new FindingsSnapshot
        {
            CreatedUtc = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc),
            GenerationStatus = FindingsSnapshotGenerationStatus.Complete,
            Findings =
            [
                new Finding
                {
                    FindingId = "unresolved-conflict",
                    FindingType = "FindingMergeConflict",
                    Category = category,
                    Severity = severity,
                    IsMuted = muted,
                    HumanReviewStatus = FindingHumanReviewStatus.Approved,
                },
            ],
        };

        var restored = JsonSerializer.Deserialize<FindingsSnapshot>(JsonSerializer.Serialize(original))!;
        AnalysisCoverageSummary coverage = AuthorityAnalysisCoverage.Evaluate(restored);

        Assert.Equal(AnalysisCoverageStates.Incomplete, coverage.State);
        Assert.False(coverage.CanAssertAbsence);
        Assert.Contains("unresolved_evidence_conflict", coverage.ReasonCodes);
        var projection = RunFindingCoverageProjection.Build(restored);
        Assert.True(projection.Summary!.HasCommitBlockingFailures);
    }

    [Theory]
    [InlineData("AcceptPrimary", false)]
    [InlineData("AcceptAlternate", false)]
    [InlineData("KeepBoth", true)]
    [InlineData("unknown", true)]
    [InlineData(null, true)]
    public void Only_recorded_adjudication_clears_a_legacy_resolved_marker(string? action, bool blocked)
    {
        var finding = new Finding { FindingId = "legacy", FindingType = "FindingMergeConflictResolved" };

        if (action is not null)
            finding.Properties["findingMerge.resolutionAction"] = action;

        var snapshot = new FindingsSnapshot { Findings = [finding] };

        Assert.Equal(blocked, AuthorityAnalysisCoverage.HasCommitBlockingFailures(snapshot));
    }
}
