using ArchLucid.Application.Governance.AgenticAiMcp;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance.Resolution;

namespace ArchLucid.Application.Governance;

public sealed class PolicyPackCoverageProofResult
{
    public int AssignmentCount
    {
        get;
        init;
    }

    public int UnprovenAssignmentCount
    {
        get;
        init;
    }
}

public static class PolicyPackCoverageProofEvaluator
{
    public static PolicyPackCoverageProofResult Evaluate(
        string governanceScopeJson,
        IReadOnlyList<Finding> findings)
    {
        return Evaluate(governanceScopeJson, findings, options: null);
    }

    public static PolicyPackCoverageProofResult Evaluate(
        string governanceScopeJson,
        IReadOnlyList<Finding> findings,
        PolicyPackCoverageProofOptions? options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(governanceScopeJson);
        ArgumentNullException.ThrowIfNull(findings);

        ExecutedEffectiveGovernanceSnapshotDescriptor? descriptor =
            ExecutedEffectiveGovernanceSnapshotJson.TryDeserialize(governanceScopeJson);

        if (descriptor?.PackAssignments is not { Count: > 0 } assignments)
        {
            return new PolicyPackCoverageProofResult
            {
                AssignmentCount = 0,
                UnprovenAssignmentCount = 0,
            };
        }

        AgenticAiMcpCuratedRulesFileDocument? agenticRules = AgenticAiMcpBundledCuratedRulesCatalog.TryGetBundled();
        IReadOnlyList<AgenticAiMcpSecureNowPathRuleProofFinding> pathFindings =
            options?.SecureNowPathFindings ?? [];
        bool contentSafetyEnabled = options?.ContentSafetyFilterEnabled ?? false;

        int unproven = 0;

        foreach (CommittedGovernancePackAssignmentSnapshot assignment in assignments)
        {
            if (HasRecordedEvaluationOutcome(assignment.EvaluationOutcome))
                continue;

            if (agenticRules is not null && AgenticAiMcpPackAssignmentDetector.ContainsAgenticRuleKeys(assignment))
            {
                bool pathRulesProven = AgenticAiMcpPackPathAssignmentProofEvaluator.AssignmentPathRulesProven(
                    assignment,
                    agenticRules,
                    pathFindings,
                    contentSafetyEnabled);

                if (AgenticAiMcpPackPathAssignmentProofEvaluator.HasAssignedPathBackedRules(assignment, agenticRules)
                    && !pathRulesProven)
                {
                    unproven++;

                    continue;
                }

                bool hasNonPathAgentKeys = HasAssignedNonPathAgentKeys(assignment, agenticRules);

                bool manifestRulesProven = AgenticAiMcpPackManifestAssignmentProofEvaluator.AssignmentManifestRulesProven(
                    assignment,
                    agenticRules,
                    options?.ExecuteGoldenManifest);

                if (!hasNonPathAgentKeys && pathRulesProven)
                    continue;

                if (hasNonPathAgentKeys && pathRulesProven && manifestRulesProven)
                    continue;
            }

            bool hasFindingSignal = findings.Any(finding =>
                !finding.IsMuted && PolicyPackFindingMatcher.MatchesAssignment(finding, assignment));

            if (hasFindingSignal)
                continue;

            unproven++;
        }

        return new PolicyPackCoverageProofResult
        {
            AssignmentCount = assignments.Count,
            UnprovenAssignmentCount = unproven,
        };
    }

    private static bool HasAssignedNonPathAgentKeys(
        CommittedGovernancePackAssignmentSnapshot assignment,
        AgenticAiMcpCuratedRulesFileDocument curatedRules)
    {
        if (assignment.ComplianceRuleKeys is not { Count: > 0 } keys)
            return false;

        HashSet<string> pathBacked = new(StringComparer.OrdinalIgnoreCase);

        foreach (AgenticAiMcpCuratedRulesFileRule rule in curatedRules.Rules ?? [])
        {
            if (rule?.Id is null || rule.SecureNowPathEvidence is null)
                continue;

            pathBacked.Add(rule.Id.Trim());
        }

        foreach (string key in keys)
        {
            if (string.IsNullOrWhiteSpace(key))
                continue;

            string trimmed = key.Trim();

            if (!trimmed.StartsWith("agent-", StringComparison.OrdinalIgnoreCase))
                continue;

            if (!pathBacked.Contains(trimmed))
                return true;
        }

        return false;
    }

    private static bool HasRecordedEvaluationOutcome(string? evaluationOutcome)
    {
        if (string.IsNullOrWhiteSpace(evaluationOutcome))
            return false;

        return string.Equals(evaluationOutcome, PolicyPackEvaluationOutcomes.Evaluated, StringComparison.Ordinal)
               || string.Equals(evaluationOutcome, PolicyPackEvaluationOutcomes.Failed, StringComparison.Ordinal)
               || string.Equals(evaluationOutcome, PolicyPackEvaluationOutcomes.NotApplicable, StringComparison.Ordinal);
    }
}