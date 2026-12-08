using ArchLucid.Contracts.Governance.Resolution;
using ArchLucid.Contracts.Manifest;

namespace ArchLucid.Application.Governance.AgenticAiMcp;

/// <summary>Rule-level summaries when assigned AI-06 rules lack path or GPI proof.</summary>
public static class AgenticAiMcpPackCoverageProofDiagnostics
{
    private const int MaxDetailSummaries = 5;

    public static IReadOnlyList<string> CollectUnprovenAssignedRuleSummaries(
        CommittedGovernancePackAssignmentSnapshot assignment,
        AgenticAiMcpCuratedRulesFileDocument curatedRules,
        IReadOnlyList<AgenticAiMcpSecureNowPathRuleProofFinding> pathFindings,
        bool contentSafetyFilterEnabled,
        GoldenManifest? manifest)
    {
        ArgumentNullException.ThrowIfNull(assignment);
        ArgumentNullException.ThrowIfNull(curatedRules);
        ArgumentNullException.ThrowIfNull(pathFindings);

        HashSet<string> assignedKeys = BuildAssignedAgentKeySet(assignment);

        if (assignedKeys.Count == 0)
            return [];

        List<string> summaries = [];
        AgenticAiMcpSecureNowPathRuleProofRequest pathRequest = new()
        {
            Findings = pathFindings,
            ContentSafetyFilterEnabled = contentSafetyFilterEnabled,
        };

        foreach (AgenticAiMcpCuratedRulesFileRule rule in curatedRules.Rules ?? [])
        {
            if (rule is null || string.IsNullOrWhiteSpace(rule.Id))
                continue;

            string ruleId = rule.Id.Trim();

            if (!assignedKeys.Contains(ruleId))
                continue;

            if (rule.SecureNowPathEvidence is not null)
            {
                AgenticAiMcpSecureNowPathRuleProofResult pathProof =
                    AgenticAiMcpSecureNowPathRuleProofEvaluator.EvaluateRule(rule, pathRequest);

                if (pathProof.Status == AgenticAiMcpSecureNowPathRuleProofStatus.Unproven)
                    summaries.Add(FormatSummary(ruleId, "SecureNow path", pathProof.Reason));
            }
            else
            {
                IReadOnlyList<string>? hints = rule.EvidenceHints;
                AgenticAiMcpGoldenManifestRuleProofResult manifestProof =
                    AgenticAiMcpGoldenManifestRuleProofEvaluator.EvaluateRule(ruleId, manifest, hints);

                if (manifestProof.Status == AgenticAiMcpGoldenManifestRuleProofStatus.Unproven)
                    summaries.Add(FormatSummary(ruleId, "GPI manifest", manifestProof.Reason));
            }
        }

        return summaries;
    }

    public static string FormatChecklistDetail(
        int unprovenAssignmentCount,
        IReadOnlyList<string> ruleSummaries)
    {
        string headline =
            $"{unprovenAssignmentCount} assigned pack(s) lack evaluation proof — evidence of scope, not compliance certification.";

        if (ruleSummaries is not { Count: > 0 })
            return headline;

        List<string> shown = ruleSummaries.Take(MaxDetailSummaries).ToList();
        string joined = string.Join("; ", shown);

        if (ruleSummaries.Count > MaxDetailSummaries)
            joined += $"; and {ruleSummaries.Count - MaxDetailSummaries} more rule(s)";

        return $"{headline} Unproven rules: {joined}.";
    }

    private static string FormatSummary(string ruleId, string proofKind, string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            return $"{ruleId} ({proofKind})";

        return $"{ruleId} ({proofKind}): {reason.Trim()}";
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