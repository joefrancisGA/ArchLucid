using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;
using ArchLucid.Core.InfraEvidence.OperatorDecisionFollowUp;

using static ArchLucid.Core.InfraEvidence.PostureLedger;
using static ArchLucid.Core.InfraEvidence.PostureObservationComparability;
using Specimen = ArchLucid.Core.InfraEvidence.PostureObservationComparability.Specimen;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>Read-only FND-221–226 bundle for Infrastructure Overview posture preview.</summary>
public static class SecureNowOperatorDecisionFollowUpComposer
{
    public sealed record FollowUp(
        PostureRiskVisibilityPairReport.View? RiskVisibility,
        IReadOnlyList<VerdictEvidenceGapPanel.Panel> EvidenceGapPanels,
        WeeklyRemediationShortlistReport.View? WeeklyShortlist,
        PreChangeSecurityConsequenceCard.View? PreChangeConsequence,
        EvidenceLinkedCombinedRiskCase.View? CombinedRiskCase,
        RepeatableScopedEvidenceCheck.RunResult? RepeatableEvidenceCheck);

    public static FollowUp Compose(IReadOnlyList<Observation> completeHistory, Observation? latestIncomplete = null)
    {
        Observation[] ordered = completeHistory
            .Where(item => item.Complete)
            .OrderByDescending(item => item.EffectiveUtc)
            .ToArray();

        PostureRiskVisibilityPairReport.View? riskVisibility = null;
        List<VerdictEvidenceGapPanel.Panel> gapPanels = [];

        if (ordered.Length >= 2)
        {
            Specimen after = PostureObservationComparability.ToSpecimen(ordered[0], null);
            Specimen before = PostureObservationComparability.ToSpecimen(ordered[1], null);
            riskVisibility = PostureRiskVisibilityPairReport.Build(before, after);
            gapPanels.AddRange(BuildGapPanels(ordered[0], latestIncomplete ?? ordered[0]));
        }
        else if (ordered.Length == 1)
        {
            gapPanels.AddRange(BuildGapPanels(ordered[0], latestIncomplete ?? ordered[0]));
        }

        WeeklyRemediationShortlistReport.View? weekly = BuildPinnedWeeklyShortlist();
        PreChangeSecurityConsequenceCard.View? consequence = BuildPinnedPreChangeConsequence(weekly);
        EvidenceLinkedCombinedRiskCase.View? combinedRisk = BuildPinnedCombinedRiskCase(ordered);
        RepeatableScopedEvidenceCheck.RunResult? repeatable = BuildPinnedRepeatableCheck(ordered);
        return new(riskVisibility, gapPanels, weekly, consequence, combinedRisk, repeatable);
    }

    private static IEnumerable<VerdictEvidenceGapPanel.Panel> BuildGapPanels(Observation observation, Observation coverageProbe)
    {
        string observed = observation.EffectiveUtc.ToString("O");
        string ingress = SecureNowPublicLoadBalancerIngressScenario.ScenarioId;
        List<(VerdictEvidenceGapPanel.VerdictRef, ResourceAnalysisCoverage.Cell)> rows = [];

        if (!coverageProbe.Complete)
        {
            rows.Add((new("ingress-path-list", ingress, observed),
                new ResourceAnalysisCoverage.Cell(
                    new ResourceAnalysisCoverage.Resource("scope", "Microsoft.Network/loadBalancers"),
                    "ingress", ResourceAnalysisCoverage.State.Partial, ResourceAnalysisCoverage.Reason.IncompleteCollection, null, null)));
        }
        else
        {
            rows.Add((new("ingress-path-list", ingress, observed),
                new ResourceAnalysisCoverage.Cell(
                    new ResourceAnalysisCoverage.Resource("scope", "Microsoft.Network/loadBalancers"),
                    "ingress", ResourceAnalysisCoverage.State.EvaluatedWithoutFindings, ResourceAnalysisCoverage.Reason.VerifiedEvaluation, null, null)));
        }

        return VerdictEvidenceGapPanel.BuildForIngressScope(rows);
    }

    private static WeeklyRemediationShortlistReport.View BuildPinnedWeeklyShortlist()
    {
        WeeklyRemediationShortlistReport.Action[] catalog =
        [
            new("nsg-shared-ingress", 2, 90, 2, true, [], ["path-a", "path-b", "path-c"], false),
            new("ticket-critical-a", 5, 60, 1, false, [], ["path-a"], false),
            new("ticket-critical-b", 4, 60, 1, false, [], ["path-b"], false),
            new("cheap-rule", 3, 15, 1, false, [], ["path-z"], true),
        ];

        var constraints = new WeeklyRemediationShortlistReport.Constraints(120, 3, "weekend-window-v1");
        return WeeklyRemediationShortlistReport.Compare(catalog, constraints, evidenceComplete: true);
    }

    private static PreChangeSecurityConsequenceCard.View BuildPinnedPreChangeConsequence(
        WeeklyRemediationShortlistReport.View? weekly)
    {
        string scope = "sub-pinned-ingress";
        var binding = new PreChangeSecurityConsequenceCard.PlanBinding(
            BaselineCaptureId: "cap-baseline-v1",
            PlanActionId: weekly?.AdvisoryBundle.ActionIds.FirstOrDefault() ?? "nsg-shared-ingress",
            PlanRevisionId: "plan-rev-3",
            EvaluatedScopeId: scope);

        PreChangeSecurityConsequenceCard.ModeledPath[] baseline =
        [
            new("path-a", "high"),
            new("path-b", "high"),
        ];
        PreChangeSecurityConsequenceCard.ModeledPath[] planned =
        [
            new("path-b", "high"),
        ];

        PreChangeSecurityConsequenceCard.View forecast = PreChangeSecurityConsequenceCard.Build(
            binding,
            scope,
            baseline,
            planned,
            approvedDependencyIds: ["dep-app-gateway"],
            modelComplete: true);

        var revised = binding with { PlanRevisionId = "plan-rev-4" };
        forecast = PreChangeSecurityConsequenceCard.InvalidateForRevisionChange(revised, binding, forecast);

        forecast = PreChangeSecurityConsequenceCard.Build(
            revised,
            scope,
            baseline,
            planned,
            approvedDependencyIds: ["dep-app-gateway"],
            modelComplete: true,
            verification: PreChangeSecurityConsequenceCard.DescribeVerification(
                runtimeResultAvailable: true,
                changeVerified: true,
                residualExposurePresent: true,
                residualCheckInconclusive: false,
                contradictsForecast: true));

        return forecast;
    }

    private static EvidenceLinkedCombinedRiskCase.View? BuildPinnedCombinedRiskCase(Observation[] ordered)
    {
        if (ordered.Length == 0)
            return null;

        EvidenceLinkedCombinedRiskCase.FindingMember[] members =
        [
            new("finding-ingress", "modeled-public-ingress", "high", "open", false),
            new("finding-sensitive-store", "sensitive-data-dependency", "high", "open", false),
        ];
        EvidenceLinkedCombinedRiskCase.EvidenceLink[] links =
        [
            new("link-1", "finding-ingress", "finding-sensitive-store",
                "Modeled ingress path reaches asset tagged with sensitive-data classification.", true),
        ];
        return EvidenceLinkedCombinedRiskCase.TryBuild("case-ingress-sensitive", members, links);
    }

    private static RepeatableScopedEvidenceCheck.RunResult? BuildPinnedRepeatableCheck(Observation[] ordered)
    {
        if (ordered.Length == 0)
            return null;

        Observation baseline = ordered[Math.Min(1, ordered.Length - 1)];
        Observation comparison = ordered[0];
        string subscription = baseline.SubscriptionId.ToString("D");
        string projection = baseline.ProjectionSha256;

        static List<string> Assets(Observation observation) =>
            observation.Exposures
                .Select(exposure => exposure.AssetId.ToString("D"))
                .Distinct(StringComparer.Ordinal)
                .ToList();

        var template = new RepeatableScopedEvidenceCheck.TemplateRef(
            RepeatableScopedEvidenceCheck.TemplatePublicIngressSinceBaseline,
            "1.0.0");
        var scope = new RepeatableScopedEvidenceCheck.ScopeBinding(subscription, baseline.CaptureId.ToString("D"), "latest-accepted-designation");
        var baselineSlice = new RepeatableScopedEvidenceCheck.CaptureSlice(
            baseline.CaptureId.ToString("D"), projection, baseline.Complete, Assets(baseline));
        var comparisonSlice = new RepeatableScopedEvidenceCheck.CaptureSlice(
            comparison.CaptureId.ToString("D"), projection, comparison.Complete, Assets(comparison));

        return RepeatableScopedEvidenceCheck.Execute(
            new(template, scope, baselineSlice, comparisonSlice),
            subscription);
    }
}