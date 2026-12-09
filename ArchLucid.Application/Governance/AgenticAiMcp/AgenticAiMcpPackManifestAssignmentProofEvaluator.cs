using ArchLucid.Contracts.Governance.Resolution;
using ArchLucid.Contracts.Manifest;

namespace ArchLucid.Application.Governance.AgenticAiMcp;

public static class AgenticAiMcpPackManifestAssignmentProofEvaluator
{
    public static bool HasAssignedNonPathAgentRules(
        CommittedGovernancePackAssignmentSnapshot assignment,
        AgenticAiMcpCuratedRulesFileDocument curatedRules)
    {
        ArgumentNullException.ThrowIfNull(assignment);
        ArgumentNullException.ThrowIfNull(curatedRules);

        HashSet<string> pathBacked = BuildPathBackedRuleIds(curatedRules);
        HashSet<string> assignedKeys = BuildAssignedAgentKeySet(assignment);

        foreach (string key in assignedKeys)
        {
            if (!pathBacked.Contains(key))
                return true;
        }

        return false;
    }

    public static bool AssignmentManifestRulesProven(
        CommittedGovernancePackAssignmentSnapshot assignment,
        AgenticAiMcpCuratedRulesFileDocument curatedRules,
        GoldenManifest? manifest)
    {
        ArgumentNullException.ThrowIfNull(assignment);
        ArgumentNullException.ThrowIfNull(curatedRules);

        HashSet<string> pathBacked = BuildPathBackedRuleIds(curatedRules);
        HashSet<string> assignedKeys = BuildAssignedAgentKeySet(assignment);

        foreach (string ruleId in assignedKeys)
        {
            if (pathBacked.Contains(ruleId))
                continue;

            IReadOnlyList<string>? evidenceHints = TryGetEvidenceHints(curatedRules, ruleId);

            AgenticAiMcpGoldenManifestRuleProofResult proof =
                AgenticAiMcpGoldenManifestRuleProofEvaluator.EvaluateRule(ruleId, manifest, evidenceHints);

            if (proof.Status != AgenticAiMcpGoldenManifestRuleProofStatus.Proven)
                return false;
        }

        return true;
    }

    private static HashSet<string> BuildPathBackedRuleIds(AgenticAiMcpCuratedRulesFileDocument curatedRules)
    {
        HashSet<string> pathBacked = new(StringComparer.OrdinalIgnoreCase);

        foreach (AgenticAiMcpCuratedRulesFileRule rule in curatedRules.Rules ?? [])
        {
            if (rule?.Id is null || rule.SecureNowPathEvidence is null)
                continue;

            pathBacked.Add(rule.Id.Trim());
        }

        return pathBacked;
    }

    private static IReadOnlyList<string>? TryGetEvidenceHints(
        AgenticAiMcpCuratedRulesFileDocument curatedRules,
        string ruleId)
    {
        foreach (AgenticAiMcpCuratedRulesFileRule rule in curatedRules.Rules ?? [])
        {
            if (rule?.Id is null)
                continue;

            if (!string.Equals(rule.Id.Trim(), ruleId, StringComparison.OrdinalIgnoreCase))
                continue;

            return rule.EvidenceHints;
        }

        return null;
    }

    private static HashSet<string> BuildAssignedAgentKeySet(CommittedGovernancePackAssignmentSnapshot assignment)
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