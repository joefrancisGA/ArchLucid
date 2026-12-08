using ArchLucid.Contracts.Governance;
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
        return CollectUnprovenAssignedRuleRows(
                assignment,
                curatedRules,
                pathFindings,
                contentSafetyFilterEnabled,
                manifest)
            .Select(row => FormatSummary(row.RuleId, row.ProofKind, row.Reason))
            .ToList();
    }

    public static IReadOnlyList<PolicyPackCoverageProofUnprovenAgentRuleRow> CollectUnprovenAssignedRuleRows(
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

        List<PolicyPackCoverageProofUnprovenAgentRuleRow> rows = [];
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
                {
                    rows.Add(new PolicyPackCoverageProofUnprovenAgentRuleRow
                    {
                        RuleId = ruleId,
                        ProofKind = "SecureNow path",
                        Reason = pathProof.Reason,
                    });
                }
            }
            else
            {
                IReadOnlyList<string>? hints = rule.EvidenceHints;
                AgenticAiMcpGoldenManifestRuleProofResult manifestProof =
                    AgenticAiMcpGoldenManifestRuleProofEvaluator.EvaluateRule(ruleId, manifest, hints);

                if (manifestProof.Status == AgenticAiMcpGoldenManifestRuleProofStatus.Unproven)
                {
                    rows.Add(new PolicyPackCoverageProofUnprovenAgentRuleRow
                    {
                        RuleId = ruleId,
                        ProofKind = "GPI manifest",
                        Reason = manifestProof.Reason,
                    });
                }
            }
        }

        return rows;
    }

    public static string FormatCoverageProofHeadline(int unprovenAssignmentCount) =>
        $"{unprovenAssignmentCount} assigned pack(s) lack evaluation proof — evidence of scope, not compliance certification.";

    public static string FormatChecklistDetail(
        int unprovenAssignmentCount,
        IReadOnlyList<string> ruleSummaries)
    {
        string headline = FormatCoverageProofHeadline(unprovenAssignmentCount);

        if (ruleSummaries is not { Count: > 0 })
            return headline;

        List<string> shown = ruleSummaries.Take(MaxDetailSummaries).ToList();
        string joined = string.Join("; ", shown);

        bool truncated = ruleSummaries.Count > MaxDetailSummaries;

        if (truncated)
            joined += $"; and {ruleSummaries.Count - MaxDetailSummaries} more rule(s)";

        string detail = $"{headline} Unproven rules: {joined}.";

        if (truncated)
            detail += " Full list: policyPackCoverageProof.unprovenAgentRules.";

        return detail;
    }

    internal static string FormatSummary(string ruleId, string proofKind, string? reason)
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