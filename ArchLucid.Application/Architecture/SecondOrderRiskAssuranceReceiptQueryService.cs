using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;

namespace ArchLucid.Application.Architecture;

public interface ISecondOrderRiskAssuranceReceiptQueryService
{
    Task<SecondOrderRiskAssuranceReceiptResponse?> TryBuildAsync(
        string runId,
        string product,
        string? primaryNodeId,
        string? standbyNodeId,
        bool includeConcentrationPreview,
        CancellationToken cancellationToken = default);

    Task<SecondOrderRiskAssuranceReceiptResponse?> TryBuildAsync(
        string runId,
        string product,
        SecondOrderRiskAssuranceReceiptRequest request,
        CancellationToken cancellationToken = default);
}

public sealed class SecondOrderRiskAssuranceReceiptQueryService(
    IRunRepository runRepository,
    IScopeContextProvider scopeContextProvider,
    OperationalDependencyGraphQuery? dependencyGraphQuery) : ISecondOrderRiskAssuranceReceiptQueryService
{
    private static readonly HashSet<string> AllowedProducts = new(StringComparer.Ordinal)
    {
        "ArchLucid",
        "SecureNow",
    };

    public Task<SecondOrderRiskAssuranceReceiptResponse?> TryBuildAsync(
        string runId,
        string product,
        string? primaryNodeId,
        string? standbyNodeId,
        bool includeConcentrationPreview,
        CancellationToken cancellationToken = default)
    {
        SecondOrderRiskAssuranceReceiptRequest request = new()
        {
            IncludeConcentrationPreview = includeConcentrationPreview,
            IncludeRecordedConcentrationPreview = includeConcentrationPreview,
        };

        if (!string.IsNullOrWhiteSpace(primaryNodeId) && !string.IsNullOrWhiteSpace(standbyNodeId))
        {
            request.FailureDomainNodePairs.Add(new FailureDomainNodePair
            {
                PrimaryNodeId = primaryNodeId.Trim(),
                StandbyNodeId = standbyNodeId.Trim(),
            });
        }

        return TryBuildAsync(runId, product, request, cancellationToken);
    }

    public async Task<SecondOrderRiskAssuranceReceiptResponse?> TryBuildAsync(
        string runId,
        string product,
        SecondOrderRiskAssuranceReceiptRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!AllowedProducts.Contains(product))
        {
            return null;
        }

        if (!Guid.TryParse(runId, out Guid runGuid) || runGuid == Guid.Empty)
        {
            return null;
        }

        ScopeContext scope = scopeContextProvider.GetCurrentScope();
        RunRecord? run = await runRepository.GetByIdAsync(scope, runGuid, cancellationToken).ConfigureAwait(false);

        if (run is null)
        {
            return null;
        }

        ProjectScopeKey projectScope = ProjectScopeKey.Create(scope.TenantId, scope.WorkspaceId, scope.ProjectId);
        Guid graphSnapshotId = run.GraphSnapshotId ?? Guid.Empty;
        SecondOrderRiskAssuranceReceiptResponse receipt = new()
        {
            RunId = runId,
            Product = product,
            OperationalDependencyGraphSnapshotId = graphSnapshotId == Guid.Empty ? null : graphSnapshotId,
        };

        receipt.EvidenceGaps.Add("synthetic_second_order_worlds_not_emulated");

        bool wantsConcentration = request.IncludeConcentrationPreview
            && (request.IncludeRecordedConcentrationPreview || request.ConcentrationContingencies.Count > 0);

        if (graphSnapshotId == Guid.Empty)
        {
            receipt.EvidenceGaps.Add("operational_dependency_graph_snapshot_absent");
        }
        else if (dependencyGraphQuery is null)
        {
            receipt.EvidenceGaps.Add("operational_dependency_graph_query_unavailable");
        }
        else
        {
            OperationalDependencyGraph? graph = await dependencyGraphQuery
                .ReadForArchitectureRunAsync(scope, new OperationalArchitectureEvidencePin(runGuid, graphSnapshotId), cancellationToken)
                .ConfigureAwait(false);

            if (graph is null)
            {
                receipt.EvidenceGaps.Add("operational_dependency_graph_unavailable");
            }
            else
            {
                ArchitectureRunSecondOrderAssuranceEvaluator.Evaluation evaluation =
                    ArchitectureRunSecondOrderAssuranceEvaluator.Evaluate(
                        graph,
                        graphSnapshotId,
                        projectScope,
                        request.FailureDomainNodePairs,
                        wantsConcentration && request.IncludeRecordedConcentrationPreview,
                        wantsConcentration ? request.ConcentrationContingencies : []);

                receipt.FailureDomainCandidates.AddRange(evaluation.FailureDomainCandidates);
                receipt.ConcentrationGraphPreview = wantsConcentration ? evaluation.ConcentrationGraphPreview : null;
                receipt.ConcentrationCompletenessGaps.AddRange(evaluation.ConcentrationCompletenessGaps);
                receipt.SecondOrderAdvisoryGaps.AddRange(evaluation.SecondOrderAdvisoryGaps);
                receipt.EvidenceGaps.AddRange(evaluation.BindingEvidenceGaps);
            }
        }

        if (string.Equals(product, "SecureNow", StringComparison.Ordinal))
        {
            receipt.EvidenceGaps.Add("securenow_independent_pathways_not_projected");
        }

        receipt.SecondOrderBlocksRecommendation =
            SystemicRootCausePortfolioSecondOrderGapPolicy.BlocksRecommendation(receipt.SecondOrderAdvisoryGaps);
        receipt.EvidenceGaps = receipt.EvidenceGaps.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
        receipt.SecondOrderAdvisoryGaps = receipt.SecondOrderAdvisoryGaps.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
        receipt.AuthorizesExecution = false;

        return receipt;
    }
}