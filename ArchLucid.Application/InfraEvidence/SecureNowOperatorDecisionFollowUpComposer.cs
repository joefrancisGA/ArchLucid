using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;
using ArchLucid.Core.InfraEvidence.OperatorDecisionFollowUp;

using static ArchLucid.Core.InfraEvidence.PostureLedger;
using static ArchLucid.Core.InfraEvidence.PostureObservationComparability;
using Specimen = ArchLucid.Core.InfraEvidence.PostureObservationComparability.Specimen;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>Read-only FND-221–223 bundle for Infrastructure Overview posture preview.</summary>
public static class SecureNowOperatorDecisionFollowUpComposer
{
    public sealed record FollowUp(
        PostureRiskVisibilityPairReport.View? RiskVisibility,
        IReadOnlyList<VerdictEvidenceGapPanel.Panel> EvidenceGapPanels,
        WeeklyRemediationShortlistReport.View? WeeklyShortlist);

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
        return new(riskVisibility, gapPanels, weekly);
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
}