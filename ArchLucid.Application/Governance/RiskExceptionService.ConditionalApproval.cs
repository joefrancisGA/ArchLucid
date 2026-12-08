using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;

namespace ArchLucid.Application.Governance;

public sealed partial class RiskExceptionService
{
    public async Task<RiskExceptionConditionalApprovalHistoryView> GetConditionalApprovalHistoryAsync(
        Guid tenantId,
        Guid riskExceptionId,
        CancellationToken cancellationToken = default)
    {
        RiskExceptionRecord? record = await repository.GetByIdAsync(tenantId, riskExceptionId, cancellationToken);

        if (record is null)
            return new(RiskExceptionConditionalApprovalHistoryStatus.NotFound, null);

        ProjectScopeKey scope = ProjectScopeKey.Create(record.TenantId, record.WorkspaceId, record.ProjectId);
        IRiskExceptionConditionalApprovalReader reader =
            conditionalApprovalReader ?? NoOpConditionalApprovalHistoryReader.Instance;

        ConditionalApprovalHistoryRead read = await reader.ReadLatestAsync(
            scope,
            riskExceptionId,
            record.FindingId,
            cancellationToken);

        return RiskExceptionConditionalApprovalHistoryMapper.ToView(read);
    }
}