using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Interfaces;

namespace ArchLucid.Application.Governance;

internal static class ConditionalRiskAcceptanceFindingLiveRiskResolver
{
    internal static async Task<int?> TryResolveRiskScoreAsync(
        IFindingInspectReadRepository? findingInspectReadRepository,
        ProjectScopeKey scope,
        RiskExceptionConditionalApprovalBasis basis,
        CancellationToken cancellationToken)
    {
        if (findingInspectReadRepository is null || string.IsNullOrWhiteSpace(basis.FindingId))
            return null;

        ScopeContext scopeContext = new()
        {
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
        };

        FindingInspectResponse? inspect = await findingInspectReadRepository.GetInspectAsync(
            scopeContext,
            basis.FindingId.Trim(),
            cancellationToken,
            FindingInspectReadOptions.MetadataOnly);

        if (inspect is null)
            return null;

        return ConditionalRiskAcceptanceObservedEvidenceAssembler.MapSeverityToRiskScore(inspect.Severity);
    }
}