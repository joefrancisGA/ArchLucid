using ArchLucid.Contracts.Governance.PolicyPacks;

namespace ArchLucid.Application.Governance.AgenticAiMcp;

public interface IAgenticAiMcpRunRuleProofQuery
{
    Task<IReadOnlyList<AgenticAiMcpRunRuleProofStatusRow>?> TryGetAssignedRuleStatusesAsync(
        Guid runKey,
        CancellationToken cancellationToken = default);
}