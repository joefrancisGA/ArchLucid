using ArchLucid.Contracts.Governance.Resolution;

namespace ArchLucid.Application.Governance.AgenticAiMcp;

public static class AgenticAiMcpPackAssignmentDetector
{
    public static bool ContainsAgenticRuleKeys(CommittedGovernancePackAssignmentSnapshot assignment)
    {
        ArgumentNullException.ThrowIfNull(assignment);

        if (assignment.ComplianceRuleKeys is not { Count: > 0 } keys)
            return false;

        foreach (string key in keys)
        {
            if (string.IsNullOrWhiteSpace(key))
                continue;

            if (key.Trim().StartsWith("agent-", StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }
}