using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.Decisioning;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.Decisioning;
using ArchLucid.Decisioning.CareerArtifacts;
using ArchLucid.Decisioning.Feasibility;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Decisioning.Services;

using Moq;

namespace ArchLucid.Decisioning.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class Fnd116DecisionConflictGateTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Equal_precedence_competing_members_cannot_reach_decision_rules(bool reverse)
    {
        Finding reportedOpen = BuildFinding("a", "a-engine", "Effective state was reported open.", FindingSeverity.Critical);
        Finding reportedClosed = BuildFinding("b", "b-engine", "Effective state was reported closed.", FindingSeverity.Info);
        var snapshot = new FindingsSnapshot();

        FindingsSnapshotAuthorityMerger.MergeAdditionalFindings(
            snapshot, reverse ? [reportedClosed, reportedOpen] : [reportedOpen, reportedClosed], TimeProvider.System);

        Assert.Contains(snapshot.Findings, finding => finding.FindingType == "FindingMergeConflict");
        Assert.Contains(snapshot.WithheldFindings, finding => finding.Reason == "merge-conflict-dropped");

        // A rule provider that would accept either member must not even be consulted.
        var rules = new Mock<IDecisionRuleProvider>(MockBehavior.Strict);
        var sut = new RuleBasedDecisionEngine(rules.Object, null!, null!, null!,
            Mock.Of<IAuthorityFeasibilityVerdictComposer>(), Mock.Of<IDecisionIntakeTrailProvider>());

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            sut.DecideAsync(Guid.NewGuid(), Guid.NewGuid(), new GraphSnapshot(), snapshot, CancellationToken.None));

        Assert.Equal(AuthorityAnalysisCoverage.EvidenceConflictMessage, exception.Message);
        rules.VerifyNoOtherCalls();
    }

    [Fact]
    public void Working_export_reports_the_same_block_for_unresolved_evidence()
    {
        var snapshot = new FindingsSnapshot
        {
            ChecklistCoverage =
            [
                new Finding { FindingId = "case-1", FindingType = "FindingMergeConflict", IsMuted = true },
            ],
        };

        var result = new CareerArtifactCompletenessValidator().Evaluate(new CareerArtifactCompletenessInput(
            CareerArtifactKind.Export, TransparencyTrail: null, EnginesSucceeded: 40, WorkingDesk: true,
            LegacySealedReExport: true, FindingsSnapshot: snapshot));

        Assert.False(result.CanRender);
        Assert.Contains(result.BlockReasons, reason => reason.Code == "unresolved_evidence_conflict");
    }

    private static Finding BuildFinding(string id, string engine, string rationale, FindingSeverity severity) =>
        new()
        {
            FindingId = id,
            FindingType = "ObservedControl",
            EngineType = engine,
            Category = "Operations",
            PolicyRuleId = "effective-control",
            Title = "Effective network access",
            Rationale = rationale,
            Severity = severity,
        };
}
