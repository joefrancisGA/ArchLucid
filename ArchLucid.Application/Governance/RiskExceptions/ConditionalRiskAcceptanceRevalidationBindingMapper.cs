using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;

namespace ArchLucid.Application.Governance;

internal static class ConditionalRiskAcceptanceRevalidationBindingMapper
{
    internal static ConditionalRiskAcceptanceRevalidationSelector.Binding? FromRecordedBasis(
        ProjectScopeKey scope,
        ConditionalApprovalHistoryRead read)
    {
        if (read.Status != ConditionalApprovalHistoryStatus.Recorded || read.Basis is not { } basis)
            return null;

        if (scope.TenantId != basis.TenantId || scope.WorkspaceId != basis.WorkspaceId || scope.ProjectId != basis.ProjectId)
            return null;

        IReadOnlyList<string> surfaces = ConditionalRiskAcceptanceSurfaceTokens.FromOriginalExposure(basis.OriginalExposure);

        return new ConditionalRiskAcceptanceRevalidationSelector.Binding(
            AcceptanceId: basis.RiskExceptionId.ToString("D"),
            FindingId: basis.FindingId,
            ControlId: basis.CompensatingControlId,
            ResourceId: basis.ResourceId.ToString("D"),
            SurfaceTokens: surfaces,
            ExpiresAtTick: ToUtcTick(basis.ExpiresUtc),
            PolicyRevision: basis.PolicyRevision);
    }

    internal static int ToUtcTick(DateTimeOffset value) =>
        checked((int)(value.UtcDateTime - DateTime.UnixEpoch).TotalSeconds);
}