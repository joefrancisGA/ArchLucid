using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Services;

namespace ArchLucid.Application.Agents.Evidence;

internal static class AgentInventoryCommitVerification
{
    internal static async Task<IReadOnlyList<string>> GetBlockingReasonsAsync(
        IReadOnlyList<Finding> findings, string runId, ScopeContext scope, AgentInventoryFindingVerifier? verifier,
        CancellationToken cancellationToken)
    {
        List<string> reasons = [];
        foreach (Finding finding in findings)
        {
            if (!AuthorityFindingAuthorityGate.IsAgentResultFinding(finding) ||
                finding.Classification == FindingClassification.ChecklistCoverage)
                continue;

            AgentInventoryFindingReceipt? receipt = AuthorityFindingAuthorityGate.ReadAgentInventoryReceipt(finding);
            if (receipt is null || verifier is null || !Guid.TryParse(runId, out Guid run) || receipt.RunId != run ||
                receipt.TenantId != scope.TenantId || receipt.WorkspaceId != scope.WorkspaceId || receipt.ProjectId != scope.ProjectId ||
                (await verifier.VerifyAsync(runId, receipt.Claim, cancellationToken)).Receipt != receipt)
            {
                reasons.Add($"The scoped independent inventory receipt for finding '{finding.FindingId}' could not be revalidated.");
            }
        }

        return reasons;
    }
}
