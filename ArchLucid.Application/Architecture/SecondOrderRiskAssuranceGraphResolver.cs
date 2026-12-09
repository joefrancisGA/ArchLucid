using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Models;

namespace ArchLucid.Application.Architecture;

/// <summary>Selects architecture-run vs SecureNow inventory graphs for FND-150 receipts.</summary>
internal static class SecondOrderRiskAssuranceGraphResolver
{
    internal sealed record ResolvedGraph(OperationalDependencyGraph Graph, Guid SnapshotId, bool SecureNowInventoryPath);

    internal static async Task<(ResolvedGraph? Result, List<string> Gaps)> TryResolveAsync(
        string product,
        RunRecord run,
        Guid runGuid,
        SystemicRootCauseRemediationAdvisoryResponse? advisory,
        OperationalDependencyGraphQuery? dependencyGraphQuery,
        ScopeContext scope,
        CancellationToken cancellationToken)
    {
        List<string> gaps = [];
        Guid architectureGraphSnapshotId = run.GraphSnapshotId ?? Guid.Empty;

        if (dependencyGraphQuery is null)
        {
            gaps.Add("operational_dependency_graph_query_unavailable");
            return (null, gaps);
        }

        if (string.Equals(product, "SecureNow", StringComparison.Ordinal)
            && advisory?.PortfolioProposalBinding?.InventorySnapshotId is Guid inventorySnapshotId
            && inventorySnapshotId != Guid.Empty)
        {
            OperationalDependencyGraph? secureNowGraph = architectureGraphSnapshotId == Guid.Empty
                ? await dependencyGraphQuery
                    .ReadForSecureNowInventoryAsync(scope, inventorySnapshotId, cancellationToken)
                    .ConfigureAwait(false)
                : await dependencyGraphQuery
                    .ReadForSecureNowInventoryAsync(
                        scope,
                        inventorySnapshotId,
                        new OperationalArchitectureEvidencePin(runGuid, architectureGraphSnapshotId),
                        cancellationToken)
                    .ConfigureAwait(false);

            if (secureNowGraph is not null)
            {
                return (new ResolvedGraph(secureNowGraph, inventorySnapshotId, true), gaps);
            }

            gaps.Add("securenow_inventory_dependency_graph_unavailable");
        }

        if (architectureGraphSnapshotId == Guid.Empty)
        {
            gaps.Add("operational_dependency_graph_snapshot_absent");
            return (null, gaps);
        }

        OperationalDependencyGraph? architectureGraph = await dependencyGraphQuery
            .ReadForArchitectureRunAsync(scope, new OperationalArchitectureEvidencePin(runGuid, architectureGraphSnapshotId), cancellationToken)
            .ConfigureAwait(false);

        if (architectureGraph is null)
        {
            gaps.Add("operational_dependency_graph_unavailable");
            return (null, gaps);
        }

        return (new ResolvedGraph(architectureGraph, architectureGraphSnapshotId, false), gaps);
    }
}