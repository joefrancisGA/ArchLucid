using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;
using ArchLucid.Core.InfraEvidence.OperatorDecisionFollowUp;

using static ArchLucid.Core.InfraEvidence.PostureObservationComparability;

using SupportRecord = ArchLucid.Core.InfraEvidence.PostureObservationComparability.Support;
using SpecimenRecord = ArchLucid.Core.InfraEvidence.PostureObservationComparability.Specimen;

using Xunit;

namespace ArchLucid.Core.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class OperatorDecisionFollowUpTests
{
    private static readonly string Ingress = SecureNowPublicLoadBalancerIngressScenario.ScenarioId;
    private static readonly SupportRecord PathA = new(Ingress, "asset-1", "high", "path-a");
    private static readonly SupportRecord PathB = PathA with { Path = "path-b" };

    [Fact]
    public void FND221_supports_newly_modeled_ingress_on_continuing_asset()
    {
        SpecimenRecord before = new("cap-1", 1, "pin-1", true, [PathA]);
        SpecimenRecord after = new("cap-2", 2, "pin-2", true, [PathA, PathB]);
        PostureRiskVisibilityPairReport.View view = PostureRiskVisibilityPairReport.Build(before, after);
        Assert.True(view.ComparisonShown);
        Assert.Contains(view.ContinuingAssetChanges, change => change.ChangeKind == PostureRiskVisibilityPairReport.ChangeModeledExposureAdded);
    }

    [Fact]
    public void FND221_incomplete_latest_observation_withholds_improvement_claim()
    {
        SpecimenRecord before = new("cap-1", 1, "pin-1", true, [PathA]);
        SpecimenRecord after = new("cap-2", 2, "pin-2", false, [PathA]);
        PostureRiskVisibilityPairReport.View view = PostureRiskVisibilityPairReport.Build(before, after);
        Assert.False(view.ComparisonShown);
        Assert.Contains("incomplete", view.Limitation ?? "", StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void FND222_denied_collection_does_not_claim_absence()
    {
        var verdict = new VerdictEvidenceGapPanel.VerdictRef("ingress", Ingress, "2026-01-01T00:00:00Z");
        ResourceAnalysisCoverage.Cell cell = new(
            new ResourceAnalysisCoverage.Resource("asset-1", "Microsoft.Network/loadBalancers"),
            "ingress", ResourceAnalysisCoverage.State.Partial, ResourceAnalysisCoverage.Reason.PermissionDenied, null, null);
        VerdictEvidenceGapPanel.Panel panel = VerdictEvidenceGapPanel.Build(verdict, cell);
        Assert.Equal(VerdictEvidenceGapPanel.PresentationPermissionDenied, panel.Presentation);
        Assert.False(panel.ClaimsAbsence);
        Assert.Contains("Reader", panel.ReadOnlyNextStep, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void FND223_shared_control_covers_more_scope_than_severity_baseline()
    {
        WeeklyRemediationShortlistReport.Action[] catalog =
        [
            new("shared", 2, 90, 2, true, [], ["p1", "p2", "p3"], false),
            new("sev-a", 5, 60, 1, false, [], ["p1"], false),
            new("sev-b", 4, 60, 1, false, [], ["p2"], false),
        ];
        var constraints = new WeeklyRemediationShortlistReport.Constraints(120, 3, "window");
        WeeklyRemediationShortlistReport.View view = WeeklyRemediationShortlistReport.Compare(catalog, constraints);
        Assert.True(view.AdvisoryBundle.CoveredPathCount > view.SeverityBaseline.CoveredPathCount);
        Assert.DoesNotContain("cheap", view.AdvisoryBundle.ActionIds);
    }

    [Fact]
    public void FND008_residual_line_reports_exposure_remains()
    {
        string line = PostureResidualExposureReporting.Describe(changeVerified: true, residualExposurePresent: true, residualCheckInconclusive: false);
        Assert.Equal(PostureResidualExposureReporting.ChangeVerifiedExposureRemains, line);
    }

    [Fact]
    public void FND224_shows_removed_and_remaining_paths_with_unknown_dependency()
    {
        var binding = new PreChangeSecurityConsequenceCard.PlanBinding("cap-1", "action-1", "rev-1", "scope-a");
        PreChangeSecurityConsequenceCard.View view = PreChangeSecurityConsequenceCard.Build(
            binding,
            "scope-a",
            [new("path-a", "high"), new("path-b", "high")],
            [new("path-b", "high")],
            ["dep-1"]);

        Assert.Contains(view.PathOutcomes, outcome => outcome.PathId == "path-a" && outcome.Effect == "modeled-exposure-removed");
        Assert.Contains(view.PathOutcomes, outcome => outcome.PathId == "path-b" && outcome.Effect == "modeled-exposure-remains");
        Assert.Contains(view.MaterialUnknowns, unknown => unknown.Contains("dep-1", StringComparison.Ordinal));
        Assert.False(view.AuthorizesApproval);
    }

    [Fact]
    public void FND224_stale_plan_revision_invalidates_prior_forecast()
    {
        var binding = new PreChangeSecurityConsequenceCard.PlanBinding("cap-1", "action-1", "rev-1", "scope-a");
        PreChangeSecurityConsequenceCard.View first = PreChangeSecurityConsequenceCard.Build(
            binding, "scope-a", [new("path-a", "high")], [], []);
        var revised = binding with { PlanRevisionId = "rev-2" };
        PreChangeSecurityConsequenceCard.View stale = PreChangeSecurityConsequenceCard.InvalidateForRevisionChange(revised, binding, first);
        Assert.Equal(PreChangeSecurityConsequenceCard.StatusStalePlan, stale.Status);
    }

    [Fact]
    public void FND224_foreign_scope_receipt_is_rejected()
    {
        var binding = new PreChangeSecurityConsequenceCard.PlanBinding("cap-1", "action-1", "rev-1", "scope-a");
        PreChangeSecurityConsequenceCard.View view = PreChangeSecurityConsequenceCard.Build(binding, "scope-b", [], [], []);
        Assert.Equal(PreChangeSecurityConsequenceCard.StatusForeignScope, view.Status);
    }

    [Fact]
    public void FND225_groups_only_when_connecting_evidence_is_supported()
    {
        EvidenceLinkedCombinedRiskCase.FindingMember[] members =
        [
            new("f1", "ingress", "high", "open", false),
            new("f2", "data", "high", "open", false),
        ];
        EvidenceLinkedCombinedRiskCase.View? unsupported = EvidenceLinkedCombinedRiskCase.TryBuild(
            "case-1", members, [new("l1", "f1", "f2", "same subnet", false)]);
        Assert.NotNull(unsupported);
        Assert.Equal(EvidenceLinkedCombinedRiskCase.StatusUnsupported, unsupported!.Status);

        EvidenceLinkedCombinedRiskCase.View? supported = EvidenceLinkedCombinedRiskCase.TryBuild(
            "case-1", members, [new("l1", "f1", "f2", "sensitive store reachable from ingress path", true)]);
        Assert.NotNull(supported);
        Assert.Equal(EvidenceLinkedCombinedRiskCase.StatusConfirmed, supported!.Status);
    }

    [Fact]
    public void FND226_rerun_reproduces_fingerprint_and_detects_new_ingress()
    {
        string subscription = "11111111-1111-1111-1111-111111111111";
        var template = new RepeatableScopedEvidenceCheck.TemplateRef(
            RepeatableScopedEvidenceCheck.TemplatePublicIngressSinceBaseline, "1.0.0");
        var scope = new RepeatableScopedEvidenceCheck.ScopeBinding(subscription, "cap-baseline", "accepted-baseline");
        var baseline = new RepeatableScopedEvidenceCheck.CaptureSlice("cap-baseline", new string('a', 64), true, ["asset-1"]);
        var comparison = new RepeatableScopedEvidenceCheck.CaptureSlice("cap-new", new string('a', 64), true, ["asset-1", "asset-2"]);
        var request = new RepeatableScopedEvidenceCheck.RunRequest(template, scope, baseline, comparison);

        RepeatableScopedEvidenceCheck.RunResult first = RepeatableScopedEvidenceCheck.Execute(request, subscription);
        RepeatableScopedEvidenceCheck.RunResult second = RepeatableScopedEvidenceCheck.Execute(request, subscription);
        Assert.Equal(first.CheckFingerprint, second.CheckFingerprint);
        Assert.Contains(first.Matches, match => match.AssetId == "asset-2" && match.Result == RepeatableScopedEvidenceCheck.ResultMatched);

        RepeatableScopedEvidenceCheck.RunResult foreign = RepeatableScopedEvidenceCheck.Execute(request, "22222222-2222-2222-2222-222222222222");
        Assert.Empty(foreign.Matches);
        Assert.NotEmpty(foreign.Limitations);
    }
}