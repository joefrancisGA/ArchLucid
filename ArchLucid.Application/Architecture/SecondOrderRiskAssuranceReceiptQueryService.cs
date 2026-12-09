using ArchLucid.Application.InfraEvidence.OperationalImpact;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.InfraEvidence;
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
    OperationalDependencyGraphQuery? dependencyGraphQuery,
    ISystemicRootCauseRemediationAdvisoryService remediationAdvisoryService) : ISecondOrderRiskAssuranceReceiptQueryService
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
        SystemicRootCauseRemediationAdvisoryResponse? advisory =
            await remediationAdvisoryService.TryGetByRunIdAsync(runId, cancellationToken).ConfigureAwait(false);

        SecondOrderRiskAssuranceReceiptResponse receipt = new()
        {
            RunId = runId,
            Product = product,
        };

        receipt.EvidenceGaps.Add("synthetic_second_order_worlds_not_emulated");

        ResolveConcentrationBinding(
            request,
            out bool wantsConcentration,
            out bool includeRecordedConcentrationPreview,
            out List<SystemicRootCauseConcentrationContingency> concentrationContingencies,
            out ArchitectureRunSecondOrderAssuranceEvaluator.ConcentrationGraphPreviewBinding? concentrationGraphPreviewBinding,
            receipt.EvidenceGaps);

        (SecondOrderRiskAssuranceGraphResolver.ResolvedGraph? resolved, List<string> resolverGaps) =
            await SecondOrderRiskAssuranceGraphResolver.TryResolveAsync(
                product,
                run,
                runGuid,
                advisory,
                dependencyGraphQuery,
                scope,
                cancellationToken)
            .ConfigureAwait(false);

        receipt.EvidenceGaps.AddRange(resolverGaps);

        if (resolved is not null)
        {
            receipt.OperationalDependencyGraphSnapshotId = resolved.SnapshotId;

            ArchitectureRunSecondOrderAssuranceEvaluator.Evaluation evaluation =
                ArchitectureRunSecondOrderAssuranceEvaluator.Evaluate(
                    resolved.Graph,
                    resolved.SnapshotId,
                    projectScope,
                    request.FailureDomainNodePairs,
                    wantsConcentration && includeRecordedConcentrationPreview,
                    wantsConcentration ? concentrationContingencies : [],
                    wantsConcentration ? concentrationGraphPreviewBinding : null);

            receipt.FailureDomainCandidates.AddRange(evaluation.FailureDomainCandidates);
            receipt.ConcentrationGraphPreview = wantsConcentration ? evaluation.ConcentrationGraphPreview : null;
            receipt.ConcentrationCompletenessGaps.AddRange(evaluation.ConcentrationCompletenessGaps);
            receipt.SecondOrderAdvisoryGaps.AddRange(evaluation.SecondOrderAdvisoryGaps);
            receipt.EvidenceGaps.AddRange(evaluation.BindingEvidenceGaps);
        }
        else if (resolved is null
            && string.Equals(product, "SecureNow", StringComparison.Ordinal)
            && (advisory?.PortfolioProposalBinding?.InventorySnapshotId is not Guid pinnedInventoryId
                || pinnedInventoryId == Guid.Empty))
        {
            receipt.EvidenceGaps.Add("securenow_inventory_snapshot_unpinned");
        }

        if (string.Equals(product, "SecureNow", StringComparison.Ordinal) && resolved?.SecureNowInventoryPath != true)
        {
            receipt.EvidenceGaps.Add("securenow_inventory_graph_not_used");
        }

        receipt.SecondOrderBlocksRecommendation =
            SystemicRootCausePortfolioSecondOrderGapPolicy.BlocksRecommendation(receipt.SecondOrderAdvisoryGaps);
        receipt.EvidenceGaps = receipt.EvidenceGaps.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
        receipt.SecondOrderAdvisoryGaps = receipt.SecondOrderAdvisoryGaps.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
        receipt.AuthorizesExecution = false;

        return receipt;
    }

    private static void ResolveConcentrationBinding(
        SecondOrderRiskAssuranceReceiptRequest request,
        out bool wantsConcentration,
        out bool includeRecordedConcentrationPreview,
        out List<SystemicRootCauseConcentrationContingency> concentrationContingencies,
        out ArchitectureRunSecondOrderAssuranceEvaluator.ConcentrationGraphPreviewBinding? concentrationGraphPreviewBinding,
        List<string> evidenceGaps)
    {
        concentrationContingencies = request.ConcentrationContingencies.ToList();
        concentrationGraphPreviewBinding = null;
        includeRecordedConcentrationPreview = request.IncludeRecordedConcentrationPreview;

        if (request.ConcentrationGraphPreviewOptions is { } graphOptions)
        {
            if (!OperationalDependencyConcentrationGraphPreviewQuery.TryValidateOptions(
                    graphOptions,
                    out int contingencyBudget,
                    out bool includeAutoN2,
                    out IReadOnlyList<IReadOnlyList<string>> explicitPairs,
                    out string? parseFailure))
            {
                evidenceGaps.Add($"concentration_graph_preview_options_invalid:{parseFailure}");
            }
            else
            {
                concentrationGraphPreviewBinding = new ArchitectureRunSecondOrderAssuranceEvaluator.ConcentrationGraphPreviewBinding(
                    contingencyBudget,
                    includeAutoN2);

                if (includeAutoN2)
                {
                    includeRecordedConcentrationPreview = true;
                }

                foreach (IReadOnlyList<string> row in explicitPairs)
                {
                    concentrationContingencies.Add(new SystemicRootCauseConcentrationContingency
                    {
                        UnavailableDependencyIds = row.ToList(),
                    });
                }
            }
        }

        wantsConcentration = request.IncludeConcentrationPreview
            && (includeRecordedConcentrationPreview || concentrationContingencies.Count > 0);
    }
}