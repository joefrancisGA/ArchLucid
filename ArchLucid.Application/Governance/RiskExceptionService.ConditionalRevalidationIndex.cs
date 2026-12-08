using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Governance;

public sealed partial class RiskExceptionService
{
    private async Task RemoveRevalidationIndexRowAsync(
        RiskExceptionRecord record,
        CancellationToken cancellationToken)
    {
        if (revalidationIndexMaintainer is null)
            return;

        ProjectScopeKey scope = ProjectScopeKey.Create(record.TenantId, record.WorkspaceId, record.ProjectId);

        await revalidationIndexMaintainer.RemoveRiskExceptionAsync(scope, record.RiskExceptionId, cancellationToken);
    }

    private async Task RefreshRevalidationIndexRowAsync(
        RiskExceptionRecord record,
        CancellationToken cancellationToken)
    {
        if (revalidationIndexMaintainer is null || string.IsNullOrWhiteSpace(record.FindingId))
            return;

        ProjectScopeKey scope = ProjectScopeKey.Create(record.TenantId, record.WorkspaceId, record.ProjectId);

        await revalidationIndexMaintainer.RefreshRecordedBasisAsync(
            scope,
            record.RiskExceptionId,
            record.FindingId.Trim(),
            cancellationToken);
    }
}