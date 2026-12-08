using ArchLucid.Contracts.Governance.Resolution;

namespace ArchLucid.Application.Governance.AgenticAiMcp;

public static class AgenticAiMcpGovernanceScopeAssignedRuleKeys
{
    public static HashSet<string> CollectAssignedAgentRuleKeys(string? governanceScopeJson)
    {
        HashSet<string> keys = new(StringComparer.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(governanceScopeJson))
            return keys;

        ExecutedEffectiveGovernanceSnapshotDescriptor? descriptor =
            ExecutedEffectiveGovernanceSnapshotJson.TryDeserialize(governanceScopeJson);

        if (descriptor?.PackAssignments is not { Count: > 0 } assignments)
            return keys;

        foreach (CommittedGovernancePackAssignmentSnapshot assignment in assignments)
        {
            if (assignment.ComplianceRuleKeys is null)
                continue;

            foreach (string key in assignment.ComplianceRuleKeys)
            {
                if (string.IsNullOrWhiteSpace(key))
                    continue;

                string trimmed = key.Trim();

                if (trimmed.StartsWith("agent-", StringComparison.OrdinalIgnoreCase))
                    keys.Add(trimmed);
            }
        }

        return keys;
    }

    public static Guid? TryGetFirstAgenticPolicyPackId(string? governanceScopeJson)
    {
        if (string.IsNullOrWhiteSpace(governanceScopeJson))
            return null;

        ExecutedEffectiveGovernanceSnapshotDescriptor? descriptor =
            ExecutedEffectiveGovernanceSnapshotJson.TryDeserialize(governanceScopeJson);

        if (descriptor?.PackAssignments is not { Count: > 0 } assignments)
            return null;

        foreach (CommittedGovernancePackAssignmentSnapshot assignment in assignments)
        {
            if (!AgenticAiMcpPackAssignmentDetector.ContainsAgenticRuleKeys(assignment))
                continue;

            if (assignment.PolicyPackId != Guid.Empty)
                return assignment.PolicyPackId;
        }

        return null;
    }
}