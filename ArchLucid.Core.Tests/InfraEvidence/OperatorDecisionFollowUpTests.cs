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
}