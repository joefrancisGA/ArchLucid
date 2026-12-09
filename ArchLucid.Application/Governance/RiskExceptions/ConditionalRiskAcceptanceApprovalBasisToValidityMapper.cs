using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Governance;

internal static class ConditionalRiskAcceptanceApprovalBasisToValidityMapper
{
    internal static ConditionalRiskAcceptanceConditionValidity.Approval? TryMapApproval(
        ProjectScopeKey scope,
        RiskExceptionConditionalApprovalBasis basis)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(basis);

        if (scope.TenantId != basis.TenantId
            || scope.WorkspaceId != basis.WorkspaceId
            || scope.ProjectId != basis.ProjectId)
        {
            return null;
        }

        ConditionalRiskAcceptanceConditionValidity.ApprovedConditions? conditions =
            ConditionalRiskAcceptanceApprovedConditionsMapper.TryMap(basis);

        return new ConditionalRiskAcceptanceConditionValidity.Approval(
            ScopeTokens(scope),
            basis.ApproverUserId.Trim(),
            ConditionalRiskAcceptanceRevalidationBindingMapper.ToUtcTick(basis.ApprovedUtc),
            ConditionalRiskAcceptanceRevalidationBindingMapper.ToUtcTick(basis.ExpiresUtc),
            conditions);
    }

    internal static IReadOnlyList<string> ScopeTokens(ProjectScopeKey scope) =>
    [
        scope.TenantId.ToString("D"),
        scope.WorkspaceId.ToString("D"),
        scope.ProjectId.ToString("D"),
    ];
}