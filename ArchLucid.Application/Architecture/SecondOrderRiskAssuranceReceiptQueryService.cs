using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.InfraEvidence;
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
    ISystemicRootCauseRemediationAdvisoryService remediationAdvisoryService,
    ISystemicRootCauseCandidateQueryService candidateQueryService,
    ISecurityEvidencePathRepository securityEvidencePathRepository) : ISecondOrderRiskAssuranceReceiptQueryService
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

        ConcentrationGraphPreviewBindingResolver.Resolution concentrationBinding =
            ConcentrationGraphPreviewBindingResolver.Resolve(request);

        receipt.EvidenceGaps.AddRange(concentrationBinding.EvidenceGaps);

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
                    concentrationBinding.WantsConcentration && concentrationBinding.IncludeRecordedConcentrationPreview,
                    concentrationBinding.WantsConcentration ? concentrationBinding.ConcentrationContingencies : [],
                    concentrationBinding.WantsConcentration ? concentrationBinding.GraphBinding : null);

            receipt.FailureDomainCandidates.AddRange(evaluation.FailureDomainCandidates);
            receipt.ConcentrationGraphPreview = concentrationBinding.WantsConcentration ? evaluation.ConcentrationGraphPreview : null;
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

        if (string.Equals(product, "SecureNow", StringComparison.Ordinal)
            && resolved is not null
            && !resolved.SecureNowInventoryPath)
        {
            receipt.EvidenceGaps.Add("securenow_inventory_graph_not_used");
        }

        SystemicRootCauseCandidateResponse? candidates =
            await candidateQueryService.TryGetByRunIdAsync(runId, cancellationToken).ConfigureAwait(false);

        if (candidates is { Candidates.Count: > 0 })
        {
            IReadOnlyList<SecurityEvidencePathWithHops> attackPathsWithHops = [];

            if (string.Equals(product, "SecureNow", StringComparison.Ordinal)
                && advisory?.PortfolioProposalBinding?.InventorySnapshotId is Guid inventorySnapshotId
                && inventorySnapshotId != Guid.Empty)
            {
                ProjectSnapshotScopeKey snapshotScope = ProjectSnapshotScopeKey.Create(projectScope, inventorySnapshotId);
                attackPathsWithHops = await securityEvidencePathRepository
                    .ListWithHopsBySnapshotAsync(snapshotScope, cancellationToken)
                    .ConfigureAwait(false);
            }

            SecondOrderRiskAttackPathPrivilegeCouplingEvaluator.Result privilegeCoupling =
                SecondOrderRiskAttackPathPrivilegeCouplingEvaluator.Evaluate(candidates.Candidates, attackPathsWithHops);

            receipt.SecondOrderAdvisoryGaps.AddRange(privilegeCoupling.SecondOrderAdvisoryGaps);
            receipt.EvidenceGaps.AddRange(privilegeCoupling.EvidenceGaps);

            List<string> pathCounterfactualGaps = SecondOrderRiskAttackPathCounterfactualEvaluator.Evaluate(
                candidates.Candidates,
                advisory?.RecommendedOptionId);

            receipt.SecondOrderAdvisoryGaps.AddRange(pathCounterfactualGaps);

            List<string> incrementalPathGaps = SecondOrderRiskAttackPathIncrementalInvalidationEvaluator.Evaluate(
                candidates.Candidates,
                advisory?.RecommendedOptionId,
                attackPathsWithHops);

            receipt.SecondOrderAdvisoryGaps.AddRange(incrementalPathGaps);

            SecondOrderRiskPortfolioActionHopInvalidationEvaluator.Result hopInvalidation =
                SecondOrderRiskPortfolioActionHopInvalidationEvaluator.Evaluate(
                    advisory,
                    candidates.Candidates,
                    attackPathsWithHops);

            receipt.SecondOrderAdvisoryGaps.AddRange(hopInvalidation.AdvisoryGaps);
            receipt.EvidenceGaps.AddRange(hopInvalidation.EvidenceGaps);

            OperationalDependencyGraph? dependencyGraph = resolved?.Graph;

            SecondOrderRiskPortfolioDependencyEdgeInvalidationEvaluator.Result dependencyEdgeInvalidation =
                SecondOrderRiskPortfolioDependencyEdgeInvalidationEvaluator.Evaluate(advisory, dependencyGraph);

            receipt.SecondOrderAdvisoryGaps.AddRange(dependencyEdgeInvalidation.AdvisoryGaps);
            receipt.EvidenceGaps.AddRange(dependencyEdgeInvalidation.EvidenceGaps);
        }

        receipt.SecondOrderBlocksRecommendation =
            SystemicRootCausePortfolioSecondOrderGapPolicy.BlocksRecommendation(receipt.SecondOrderAdvisoryGaps);
        receipt.EvidenceGaps = receipt.EvidenceGaps.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
        receipt.SecondOrderAdvisoryGaps = receipt.SecondOrderAdvisoryGaps.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
        receipt.AuthorizesExecution = false;

        return receipt;
    }
}