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

    public async Task<SecondOrderRiskAssuranceReceiptResponse?> TryBuildAsync(
        string runId,
        string product,
        string? primaryNodeId,
        string? standbyNodeId,
        bool includeConcentrationPreview,
        CancellationToken cancellationToken = default)
    {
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
                SecondOrderRiskAssuranceReceiptBinder.BindGraphOutputs(
                    graph,
                    graphSnapshotId,
                    projectScope,
                    primaryNodeId,
                    standbyNodeId,
                    includeConcentrationPreview,
                    receipt);
            }
        }

        if (string.Equals(product, "SecureNow", StringComparison.Ordinal))
        {
            receipt.EvidenceGaps.Add("securenow_independent_pathways_not_projected");
        }

        receipt.EvidenceGaps = receipt.EvidenceGaps.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
        receipt.AuthorizesExecution = false;

        return receipt;
    }
}