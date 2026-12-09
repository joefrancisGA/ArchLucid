using ArchLucid.Application.InfraEvidence.OperationalImpact;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Architecture;

/// <summary>Maps sealed operational dependency graphs to FND-150 architecture-run candidate receipts.</summary>
public static class SecondOrderRiskAssuranceReceiptBinder
{
    public static void BindGraphOutputs(
        OperationalDependencyGraph graph,
        Guid graphSnapshotId,
        ProjectScopeKey projectScope,
        string? primaryNodeId,
        string? standbyNodeId,
        bool includeConcentrationPreview,
        SecondOrderRiskAssuranceReceiptResponse receipt)
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(receipt);

        TryAddFailureDomainCandidate(graph, primaryNodeId, standbyNodeId, receipt);

        if (!includeConcentrationPreview)
        {
            return;
        }

        BindConcentrationPreview(projectScope, graphSnapshotId, graph, receipt);
    }

    private static void TryAddFailureDomainCandidate(
        OperationalDependencyGraph graph,
        string? primaryNodeId,
        string? standbyNodeId,
        SecondOrderRiskAssuranceReceiptResponse receipt)
    {
        if (string.IsNullOrWhiteSpace(primaryNodeId) || string.IsNullOrWhiteSpace(standbyNodeId))
        {
            return;
        }

        FailureDomainIndependenceAdvisoryResponse? advisory = FailureDomainIndependenceAdvisoryService.TryEvaluateRecordedGraph(
            graph,
            primaryNodeId.Trim(),
            standbyNodeId.Trim());

        if (advisory is null)
        {
            receipt.EvidenceGaps.Add("failure_domain_pair_unavailable");
            return;
        }

        receipt.FailureDomainCandidates.Add(new SecondOrderRiskFailureDomainCandidateReceipt
        {
            PrimaryNodeId = primaryNodeId.Trim(),
            StandbyNodeId = standbyNodeId.Trim(),
            Advisory = advisory,
        });
    }

    private static void BindConcentrationPreview(
        ProjectScopeKey projectScope,
        Guid graphSnapshotId,
        OperationalDependencyGraph graph,
        SecondOrderRiskAssuranceReceiptResponse receipt)
    {
        OperationalDependencyConcentrationGraphPreviewResponse? graphPreview =
            OperationalDependencyConcentrationAdvisoryService.TryPreviewFromRecordedGraph(projectScope, graphSnapshotId, graph);

        if (graphPreview is null)
        {
            receipt.EvidenceGaps.Add("concentration_scenario_unavailable");
            return;
        }

        receipt.ConcentrationCompletenessGaps.AddRange(graphPreview.CompletenessGaps);
        receipt.ConcentrationGraphPreview = graphPreview;

        if (graphPreview.Preview is null && graphPreview.CompletenessGaps.Contains("no_critical_dependency_edges", StringComparer.Ordinal))
        {
            return;
        }

        if (graphPreview.Preview is null)
        {
            receipt.EvidenceGaps.Add("concentration_preview_invalid");
        }
    }
}