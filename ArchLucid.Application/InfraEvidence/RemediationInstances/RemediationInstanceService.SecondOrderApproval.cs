using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.RemediationInstances;

public sealed partial class RemediationInstanceService
{
    private async Task<RemediationInstanceOperationResult?> TryBlockApprovalForSecondOrderRiskAsync(
        ScopeContext scope,
        CancellationToken cancellationToken)
    {
        if (secondOrderWorkbenchAdvisory is null)
        {
            return null;
        }

        ProjectScopeKey projectScope = scope.ToProjectScopeKey();
        RemediationSecondOrderPlanningAdvisory? advisory =
            await secondOrderWorkbenchAdvisory.ReadAsync(projectScope, cancellationToken);

        if (advisory is not { BlocksApproval: true })
        {
            return null;
        }

        string detail = advisory.Reasons.Count > 0
            ? string.Join("; ", advisory.Reasons)
            : "Second-order operational risk review blocks approval.";

        return Failed($"Approval is blocked by second-order operational risk review ({advisory.Verdict}): {detail}");
    }
}