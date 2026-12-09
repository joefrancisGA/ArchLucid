using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;

namespace ArchLucid.Application.Governance;

/// <summary>Runs FND-137 clock checkpoint selection per project scope before waiver expiry is persisted.</summary>
public sealed class ConditionalRiskAcceptanceRevalidationTenantClockNotifier(
    IRiskExceptionRepository riskExceptionRepository,
    IConditionalRiskAcceptanceRevalidationClockListener? clockListener = null)
{
    public async Task NotifyTenantClockCheckpointsAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        if (tenantId == Guid.Empty || clockListener is null)
            return;

        IReadOnlyList<RiskExceptionRecord> activeRows =
            await riskExceptionRepository.ListActiveForTenantAsync(tenantId, projectId: null, cancellationToken);

        if (activeRows.Count == 0)
            return;

        HashSet<(Guid TenantId, Guid WorkspaceId, Guid ProjectId)> scopes = new();

        foreach (RiskExceptionRecord record in activeRows)
        {
            if (record.TenantId == Guid.Empty || record.WorkspaceId == Guid.Empty || record.ProjectId == Guid.Empty)
                continue;

            scopes.Add((record.TenantId, record.WorkspaceId, record.ProjectId));
        }

        foreach ((Guid scopeTenantId, Guid workspaceId, Guid projectId) in scopes.OrderBy(static key => key.ProjectId))
        {
            ScopeContext scope = new()
            {
                TenantId = scopeTenantId,
                WorkspaceId = workspaceId,
                ProjectId = projectId,
            };

            await clockListener.NotifyClockCheckpointAsync(scope, cancellationToken);
        }
    }
}