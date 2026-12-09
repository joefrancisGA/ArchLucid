using ArchLucid.Contracts.Governance.Resolution;

namespace ArchLucid.Application.Governance.AgenticAiMcp;

/// <summary>
///     Ensures assigned AI-06 path-backed rules have cited SecureNow evidence before an assignment counts as proven.
/// </summary>
public static class AgenticAiMcpPackPathAssignmentProofEvaluator
{
    public static bool HasAssignedPathBackedRules(
        CommittedGovernancePackAssignmentSnapshot assignment,
        AgenticAiMcpCuratedRulesFileDocument curatedRules)
    {
        ArgumentNullException.ThrowIfNull(assignment);
        ArgumentNullException.ThrowIfNull(curatedRules);

        HashSet<string> assignedKeys = BuildAssignedKeySet(assignment);

        foreach (AgenticAiMcpCuratedRulesFileRule rule in curatedRules.Rules ?? [])
        {
            if (rule?.Id is null || rule.SecureNowPathEvidence is null)
                continue;

            if (assignedKeys.Contains(rule.Id.Trim()))
                return true;
        }

        return false;
    }

    public static bool AssignmentPathRulesProven(
        CommittedGovernancePackAssignmentSnapshot assignment,
        AgenticAiMcpCuratedRulesFileDocument curatedRules,
        IReadOnlyList<AgenticAiMcpSecureNowPathRuleProofFinding> secureNowPathFindings,
        bool contentSafetyFilterEnabled)
    {
        ArgumentNullException.ThrowIfNull(assignment);
        ArgumentNullException.ThrowIfNull(curatedRules);
        ArgumentNullException.ThrowIfNull(secureNowPathFindings);

        if (!AgenticAiMcpPackAssignmentDetector.ContainsAgenticRuleKeys(assignment))
            return true;

        HashSet<string> assignedKeys = BuildAssignedKeySet(assignment);

        if (assignedKeys.Count == 0)
            return true;

        AgenticAiMcpSecureNowPathRuleProofRequest request = new()
        {
            Findings = secureNowPathFindings,
            ContentSafetyFilterEnabled = contentSafetyFilterEnabled,
        };

        foreach (AgenticAiMcpCuratedRulesFileRule rule in curatedRules.Rules ?? [])
        {
            if (rule is null || string.IsNullOrWhiteSpace(rule.Id))
                continue;

            if (!assignedKeys.Contains(rule.Id.Trim()))
                continue;

            if (rule.SecureNowPathEvidence is null)
                continue;

            AgenticAiMcpSecureNowPathRuleProofResult proof =
                AgenticAiMcpSecureNowPathRuleProofEvaluator.EvaluateRule(rule, request);

            if (proof.Status == AgenticAiMcpSecureNowPathRuleProofStatus.Unproven)
                return false;
        }

        return true;
    }

    private static HashSet<string> BuildAssignedKeySet(CommittedGovernancePackAssignmentSnapshot assignment)
    {
        HashSet<string> keys = new(StringComparer.OrdinalIgnoreCase);

        if (assignment.ComplianceRuleKeys is null)
            return keys;

        foreach (string key in assignment.ComplianceRuleKeys)
        {
            if (string.IsNullOrWhiteSpace(key))
                continue;

            string trimmed = key.Trim();

            if (trimmed.StartsWith("agent-", StringComparison.OrdinalIgnoreCase))
                keys.Add(trimmed);
        }

        return keys;
    }
}