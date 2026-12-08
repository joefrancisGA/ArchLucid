using ArchLucid.Application.Analysis.HistoricalRevalidation;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Tests.Analysis.HistoricalRevalidation;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class HistoricalFindingMaterialityTests
{
    private static readonly ProjectScopeKey Scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    [Theory]
    [InlineData("wording", nameof(HistoricalFindingChange.WordingOnly))]
    [InlineData("order", nameof(HistoricalFindingChange.Unchanged))]
    [InlineData("loss", nameof(HistoricalFindingChange.RecommendationEvidenceLost))]
    [InlineData("replacement", nameof(HistoricalFindingChange.RecommendationEvidenceLost))]
    [InlineData("action", nameof(HistoricalFindingChange.DecisionChanged))]
    [InlineData("basis", nameof(HistoricalFindingChange.DecisionChanged))]
    [InlineData("no-original-evidence", nameof(HistoricalFindingChange.Inconclusive))]
    [InlineData("incomplete", nameof(HistoricalFindingChange.Inconclusive))]
    [InlineData("missing-basis", nameof(HistoricalFindingChange.Inconclusive))]
    [InlineData("other-scope", nameof(HistoricalFindingChange.Inconclusive))]
    [InlineData("other-finding", nameof(HistoricalFindingChange.Inconclusive))]
    public void Compare_separates_wording_and_recommendation_evidence(string change, string expected)
    {
        Finding original = NewFinding(), corrected = NewFinding();

        if (change == "wording") corrected.Rationale = "The same scoped evidence supports this action.";

        if (change == "order") corrected.EvidenceRefs.Reverse();

        if (change is "loss" or "replacement") corrected.EvidenceRefs.Remove("inventory:acl");

        if (change == "replacement") corrected.EvidenceRefs.Add("inventory:unrelated");

        if (change == "action") corrected.RecommendedActions = ["Monitor without changing ingress"];

        if (change == "no-original-evidence") original.EvidenceRefs.Clear();

        if (change == "other-finding") corrected.FindingId = "different";
        var correctedScope = change == "other-scope"
            ? ProjectScopeKey.Create(Scope.TenantId, Scope.WorkspaceId, Guid.NewGuid())
            : Scope;
        string? key = change switch { "basis" => "decision-2", "missing-basis" => null, _ => "decision-1" };

        Assert.Equal(expected, HistoricalFindingMateriality.Compare(
            Scope, original, "decision-1", correctedScope, corrected, key, change != "incomplete").ToString());
    }

    [Fact]
    public void Offline_report_distinguishes_changes_and_does_not_treat_a_missing_finding_as_withdrawn()
    {
        static HistoricalFindingComparisonReport.Observation Make(string id, Action<Finding>? change = null)
        {
            var finding = NewFinding();
            finding.FindingId = id;
            change?.Invoke(finding);
            return new(finding, "decision-1");
        }

        var rows = HistoricalFindingComparisonReport.Build(Scope,
            [Make("wording"), Make("loss"), Make("action"), Make("missing")],
            Scope,
            [Make("wording", finding => finding.Title = "Reworded"), Make("loss", finding => finding.EvidenceRefs.Clear()),
                Make("action", finding => finding.RecommendedActions = ["Keep monitoring"])],
            hasComparableEvidenceCoverage: true);

        Assert.Collection(rows,
            row => Assert.Equal(new("action", HistoricalFindingChange.DecisionChanged), row),
            row => Assert.Equal(new("loss", HistoricalFindingChange.RecommendationEvidenceLost), row),
            row => Assert.Equal(new("missing", HistoricalFindingChange.Inconclusive), row),
            row => Assert.Equal(new("wording", HistoricalFindingChange.WordingOnly), row));
    }

    [Fact]
    public void Rollup_marks_campaign_material_when_any_finding_decision_changed()
    {
        static HistoricalFindingComparisonReport.Observation Make(string id, Action<Finding>? change = null)
        {
            var finding = NewFinding();
            finding.FindingId = id;
            change?.Invoke(finding);
            return new(finding, "decision-1");
        }

        var rows = HistoricalFindingComparisonReport.Build(Scope,
            [Make("wording"), Make("action"), Make("missing")],
            Scope,
            [Make("wording", finding => finding.Title = "Reworded"),
                Make("action", finding => finding.RecommendedActions = ["Keep monitoring"])],
            hasComparableEvidenceCoverage: true);

        Assert.Equal(Core.Analysis.HistoricalRevalidation.HistoricalCorrectionMateriality.VerifiedMaterial,
            HistoricalFindingMaterialityRollup.Rollup(rows));
    }

    [Fact]
    public void Offline_report_rejects_foreign_scopes_and_duplicate_observations()
    {
        var one = new HistoricalFindingComparisonReport.Observation(NewFinding(), "decision-1");
        var foreign = ProjectScopeKey.Create(Scope.TenantId, Scope.WorkspaceId, Guid.NewGuid());
        Assert.Throws<ArgumentException>(() => HistoricalFindingComparisonReport.Build(Scope, [one], foreign, [one], true));
        Assert.Throws<ArgumentException>(() => HistoricalFindingComparisonReport.Build(Scope, [one], Scope, [one, one], true));
        Assert.Equal(HistoricalFindingChange.Inconclusive,
            Assert.Single(HistoricalFindingComparisonReport.Build(Scope, [one], Scope, [one], false)).Change);
    }

    [Fact]
    public void Adjudication_gate_flags_inconclusive_and_high_severity_decision_changes()
    {
        static HistoricalFindingComparisonReport.Observation Make(string id, Action<Finding>? change = null)
        {
            Finding finding = NewFinding();
            finding.FindingId = id;
            change?.Invoke(finding);
            return new(finding, "decision-1");
        }

        IReadOnlyList<HistoricalFindingComparisonReport.Row> rows = HistoricalFindingComparisonReport.Build(Scope,
            [Make("severe"), Make("wording"), Make("missing")],
            Scope,
            [Make("severe", finding => finding.Severity = FindingSeverity.Error),
                Make("wording", finding => finding.Title = "Reworded")],
            hasComparableEvidenceCoverage: true);
        Dictionary<string, (Finding Original, Finding Corrected)> pairs = rows
            .Where(row => row.FindingId is not "missing")
            .ToDictionary(
                row => row.FindingId,
                row =>
                {
                    Finding original = NewFinding();
                    original.FindingId = row.FindingId;
                    Finding corrected = NewFinding();
                    corrected.FindingId = row.FindingId;

                    if (row.FindingId == "severe")
                        corrected.Severity = FindingSeverity.Error;

                    if (row.FindingId == "wording")
                        corrected.Title = "Reworded";
                    return (original, corrected);
                },
                StringComparer.Ordinal);

        HistoricalFindingMaterialityAdjudicationGate.Result gate = HistoricalFindingMaterialityAdjudicationGate.Evaluate(
            Scope, rows, pairs, new DefaultHistoricalFindingMaterialityCriteria());

        Assert.True(gate.RequiresHumanAdjudication);
        Assert.Contains(gate.Pending, pending => pending.FindingId == "severe");
        Assert.Contains(gate.Pending, pending => pending.FindingId == "missing");
        Assert.DoesNotContain(gate.Pending, pending => pending.FindingId == "wording");
    }

    [Fact]
    public void Campaign_assessment_combines_rollup_adjudication_and_notice_triage()
    {
        static HistoricalFindingComparisonReport.Observation Make(string id, Action<Finding>? change = null)
        {
            Finding finding = NewFinding();
            finding.FindingId = id;
            change?.Invoke(finding);
            return new(finding, "decision-1");
        }

        HistoricalCorrectionMaterialityAssessment.Result assessment = HistoricalCorrectionMaterialityAssessment.Assess(
            Scope,
            [Make("stable"), Make("severe")],
            [Make("stable"), Make("severe", finding => finding.Severity = FindingSeverity.Critical)],
            true,
            Core.Analysis.HistoricalRevalidation.HistoricalCorrectionNoticeObligation.RecordedNone,
            true);

        Assert.Equal(Core.Analysis.HistoricalRevalidation.HistoricalCorrectionMateriality.VerifiedMaterial, assessment.Materiality);
        Assert.True(assessment.HumanAdjudicationPending);
        Assert.Equal(DefaultHistoricalFindingMaterialityCriteria.Version, assessment.CriteriaVersion);
        Assert.Equal(HistoricalCorrectionNoticePreview.ReviewRequired, assessment.NoticePreviewRecommendation);
    }

    [Fact]
    public void Notice_preview_requires_review_when_human_adjudication_is_pending()
    {
        Assert.Equal(HistoricalCorrectionNoticePreview.ReviewRequired,
            HistoricalCorrectionNoticePreview.Preview(
                Core.Analysis.HistoricalRevalidation.HistoricalCorrectionMateriality.VerifiedNoChange,
                Core.Analysis.HistoricalRevalidation.HistoricalCorrectionNoticeObligation.RecordedNone,
                scopeVerified: true,
                humanAdjudicationPending: true));
    }

    private static Finding NewFinding() => new()
    {
        FindingId = "finding:test",
        FindingType = "access-boundary",
        Title = "Public ingress",
        Rationale = "Evidence supports changing the ingress setting.",
        EvidenceRefs = ["inventory:acl", "inventory:route"],
        RecommendedActions = ["Disable public ingress"],
    };
}
