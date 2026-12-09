namespace ArchLucid.Application.Governance.AgenticAiMcp;

public static class AgenticAiMcpSecureNowPathRuleProofEvaluator
{
    public static IReadOnlyList<AgenticAiMcpSecureNowPathRuleProofResult> EvaluateAll(
        AgenticAiMcpCuratedRulesFileDocument document,
        AgenticAiMcpSecureNowPathRuleProofRequest request)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(request);

        List<AgenticAiMcpSecureNowPathRuleProofResult> results = new(document.Rules!.Count);

        foreach (AgenticAiMcpCuratedRulesFileRule rule in document.Rules!)
        {
            if (rule is null || string.IsNullOrWhiteSpace(rule.Id))
                continue;

            results.Add(EvaluateRule(rule, request));
        }

        return results;
    }

    public static AgenticAiMcpSecureNowPathRuleProofResult EvaluateRule(
        AgenticAiMcpCuratedRulesFileRule rule,
        AgenticAiMcpSecureNowPathRuleProofRequest request)
    {
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentNullException.ThrowIfNull(request);

        string ruleId = rule.Id!.Trim();
        AgenticAiMcpCuratedRulesFilePathEvidence? pathEvidence = rule.SecureNowPathEvidence;

        if (pathEvidence is null || string.IsNullOrWhiteSpace(pathEvidence.OperationalFindingMetadataKey))
        {
            return new AgenticAiMcpSecureNowPathRuleProofResult
            {
                RuleId = ruleId,
                Status = AgenticAiMcpSecureNowPathRuleProofStatus.NotApplicable,
                Reason = "Rule is manifest-review only for automated SecureNow path proof.",
            };
        }

        string metadataKey = pathEvidence.OperationalFindingMetadataKey.Trim();

        if (pathEvidence.ConfigurationEvidenceAloneInsufficient && request.ContentSafetyFilterEnabled)
        {
            bool pathProven = TryFindProvenFinding(request.Findings, metadataKey, pathEvidence.RequiresCitedPathId);

            if (!pathProven)
            {
                return new AgenticAiMcpSecureNowPathRuleProofResult
                {
                    RuleId = ruleId,
                    Status = AgenticAiMcpSecureNowPathRuleProofStatus.Unproven,
                    Reason = "Content safety or prompt filter configuration alone does not satisfy cited-path evidence.",
                };
            }
        }

        if (TryFindProvenFinding(request.Findings, metadataKey, pathEvidence.RequiresCitedPathId))
        {
            return new AgenticAiMcpSecureNowPathRuleProofResult
            {
                RuleId = ruleId,
                Status = AgenticAiMcpSecureNowPathRuleProofStatus.Proven,
                Reason = "Cited operational finding metadata and PathId present.",
            };
        }

        return new AgenticAiMcpSecureNowPathRuleProofResult
        {
            RuleId = ruleId,
            Status = AgenticAiMcpSecureNowPathRuleProofStatus.Unproven,
            Reason = "No operational finding cites the required SecureNow path evidence.",
        };
    }

    private static bool TryFindProvenFinding(
        IReadOnlyList<AgenticAiMcpSecureNowPathRuleProofFinding> findings,
        string metadataKey,
        bool requiresCitedPathId)
    {
        foreach (AgenticAiMcpSecureNowPathRuleProofFinding finding in findings)
        {
            if (finding is null)
                continue;

            if (!finding.Metadata.TryGetValue(metadataKey, out string? metadataValue)
                || !string.Equals(metadataValue, "true", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (requiresCitedPathId && (!finding.PathId.HasValue || finding.PathId.Value == Guid.Empty))
                continue;

            return true;
        }

        return false;
    }
}