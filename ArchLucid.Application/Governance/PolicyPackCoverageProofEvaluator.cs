using ArchLucid.Application.Governance.AgenticAiMcp;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance;
using ArchLucid.Contracts.Governance.Resolution;
using ArchLucid.Contracts.Manifest;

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

    public IReadOnlyList<string> UnprovenAgentRuleSummaries
    {
        get;
        init;
    } = [];

    public IReadOnlyList<PolicyPackCoverageProofUnprovenAgentRuleRow> UnprovenAgentRules
    {
        get;
        init;
    } = [];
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
        List<string> unprovenAgentRuleSummaries = [];
        List<PolicyPackCoverageProofUnprovenAgentRuleRow> unprovenAgentRules = [];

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
                    AppendAgentRuleSummaries(
                        unprovenAgentRuleSummaries,
                        unprovenAgentRules,
                        assignment,
                        agenticRules,
                        pathFindings,
                        contentSafetyEnabled,
                        options?.ExecuteGoldenManifest);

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

            if (agenticRules is not null && AgenticAiMcpPackAssignmentDetector.ContainsAgenticRuleKeys(assignment))
            {
                AppendAgentRuleSummaries(
                    unprovenAgentRuleSummaries,
                    unprovenAgentRules,
                    assignment,
                    agenticRules,
                    pathFindings,
                    contentSafetyEnabled,
                    options?.ExecuteGoldenManifest);
            }

            unproven++;
        }

        return new PolicyPackCoverageProofResult
        {
            AssignmentCount = assignments.Count,
            UnprovenAssignmentCount = unproven,
            UnprovenAgentRuleSummaries = unprovenAgentRuleSummaries,
            UnprovenAgentRules = unprovenAgentRules,
        };
    }

    private static void AppendAgentRuleSummaries(
        List<string> summaryDestination,
        List<PolicyPackCoverageProofUnprovenAgentRuleRow> rowDestination,
        CommittedGovernancePackAssignmentSnapshot assignment,
        AgenticAiMcpCuratedRulesFileDocument curatedRules,
        IReadOnlyList<AgenticAiMcpSecureNowPathRuleProofFinding> pathFindings,
        bool contentSafetyFilterEnabled,
        GoldenManifest? manifest)
    {
        IReadOnlyList<PolicyPackCoverageProofUnprovenAgentRuleRow> rows =
            AgenticAiMcpPackCoverageProofDiagnostics.CollectUnprovenAssignedRuleRows(
                assignment,
                curatedRules,
                pathFindings,
                contentSafetyFilterEnabled,
                manifest);

        foreach (PolicyPackCoverageProofUnprovenAgentRuleRow row in rows)
        {
            string summary = AgenticAiMcpPackCoverageProofDiagnostics.FormatSummary(
                row.RuleId,
                row.ProofKind,
                row.Reason);

            if (!summaryDestination.Contains(summary, StringComparer.Ordinal))
                summaryDestination.Add(summary);

            bool alreadyListed = rowDestination.Any(existing =>
                string.Equals(existing.RuleId, row.RuleId, StringComparison.OrdinalIgnoreCase)
                && string.Equals(existing.ProofKind, row.ProofKind, StringComparison.Ordinal));

            if (!alreadyListed)
                rowDestination.Add(row);
        }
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