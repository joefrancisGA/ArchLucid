using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.Governance;

/// <summary>Read-only hook when inventory materializes; does not mutate waivers or suppression.</summary>
public interface IConditionalRiskAcceptanceRevalidationListener
{
    Task NotifyInventoryMaterializedAsync(
        ScopeContext scope,
        Guid inventorySnapshotId,
        AzureInventoryDiffComputeResult? diff,
        CancellationToken cancellationToken = default);
}