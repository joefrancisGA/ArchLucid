using ArchLucid.Contracts.Governance.Resolution;

namespace ArchLucid.Application.Governance.AgenticAiMcp;

/// <summary>Detects when execute-time governance scope needs SecureNow operational findings for AI-06 path proof.</summary>
public static class AgenticAiMcpGovernanceScopeProbe
{
    public static bool MayRequireAgenticCoverageProof(string governanceScopeJson)
    {
        if (string.IsNullOrWhiteSpace(governanceScopeJson))
            return false;

        ExecutedEffectiveGovernanceSnapshotDescriptor? descriptor =
            ExecutedEffectiveGovernanceSnapshotJson.TryDeserialize(governanceScopeJson);

        if (descriptor?.PackAssignments is not { Count: > 0 } assignments)
            return false;

        foreach (CommittedGovernancePackAssignmentSnapshot assignment in assignments)
        {
            if (AgenticAiMcpPackAssignmentDetector.ContainsAgenticRuleKeys(assignment))
                return true;
        }

        return false;
    }

    public static bool MayRequireOperationalPathFindings(string governanceScopeJson)
    {
        if (string.IsNullOrWhiteSpace(governanceScopeJson))
            return false;

        ExecutedEffectiveGovernanceSnapshotDescriptor? descriptor =
            ExecutedEffectiveGovernanceSnapshotJson.TryDeserialize(governanceScopeJson);

        if (descriptor?.PackAssignments is not { Count: > 0 } assignments)
            return false;

        AgenticAiMcpCuratedRulesFileDocument? curatedRules = AgenticAiMcpBundledCuratedRulesCatalog.TryGetBundled();

        if (curatedRules is null)
            return false;

        foreach (CommittedGovernancePackAssignmentSnapshot assignment in assignments)
        {
            if (!AgenticAiMcpPackAssignmentDetector.ContainsAgenticRuleKeys(assignment))
                continue;

            if (AgenticAiMcpPackPathAssignmentProofEvaluator.HasAssignedPathBackedRules(assignment, curatedRules))
                return true;
        }

        return false;
    }

    public static bool MayRequireContentSafetyInventoryProbe(string governanceScopeJson)
    {
        if (string.IsNullOrWhiteSpace(governanceScopeJson))
            return false;

        ExecutedEffectiveGovernanceSnapshotDescriptor? descriptor =
            ExecutedEffectiveGovernanceSnapshotJson.TryDeserialize(governanceScopeJson);

        if (descriptor?.PackAssignments is not { Count: > 0 } assignments)
            return false;

        AgenticAiMcpCuratedRulesFileDocument? curatedRules = AgenticAiMcpBundledCuratedRulesCatalog.TryGetBundled();

        if (curatedRules is null)
            return false;

        HashSet<string> assignedKeys = new(StringComparer.OrdinalIgnoreCase);

        foreach (CommittedGovernancePackAssignmentSnapshot assignment in assignments)
        {
            if (assignment.ComplianceRuleKeys is null)
                continue;

            foreach (string key in assignment.ComplianceRuleKeys)
            {
                if (string.IsNullOrWhiteSpace(key))
                    continue;

                assignedKeys.Add(key.Trim());
            }
        }

        foreach (AgenticAiMcpCuratedRulesFileRule rule in curatedRules.Rules ?? [])
        {
            if (rule?.Id is null || rule.SecureNowPathEvidence is null)
                continue;

            if (!rule.SecureNowPathEvidence.ConfigurationEvidenceAloneInsufficient)
                continue;

            if (assignedKeys.Contains(rule.Id.Trim()))
                return true;
        }

        return false;
    }
}