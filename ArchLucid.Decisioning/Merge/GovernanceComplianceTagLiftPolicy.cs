using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Manifest;
using ArchLucid.Decisioning.Decisions;
using ArchLucid.Decisioning.Findings;

namespace ArchLucid.Decisioning.Merge;

/// <summary>
///     TB-1196 / DR-15: preserves the prose quarantine. Agent findings do not originate compliance tags.
/// </summary>
public static class GovernanceComplianceTagLiftPolicy
{
    public static void Apply(
        GoldenManifest manifest,
        ArchitectureFinding finding,
        AgentResult result,
        DecisionMergeResult output)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentNullException.ThrowIfNull(finding);
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(output);

        if (!string.Equals(finding.Category, "Compliance", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (!AgentArchitectureFindingEmissionGate.HasTypedEmission(finding))
        {
            return;
        }

        string? policyRuleId = finding.PolicyRuleId?.Trim();

        // An agent's policy ID, like its prose, is not authority to assign a compliance tag.
        if (!string.IsNullOrWhiteSpace(policyRuleId))
            return;

        if (!string.IsNullOrWhiteSpace(finding.Message))
        {
            QuarantineProseTagCandidate(result, finding, output);
        }
    }

    private static void QuarantineProseTagCandidate(
        AgentResult result,
        ArchitectureFinding finding,
        DecisionMergeResult output)
    {
        result.WithheldFindings.Add(WithheldFindingSummaryMapper.FromQuarantinedComplianceTagProse(finding, result));

        DecisionMergeTraceRecorder.AddTrace(
            output,
            result.RunId,
            "ComplianceTagProseQuarantined",
            $"Quarantined compliance tag candidate from {result.AgentType} finding prose — pack rule id required.",
            new Dictionary<string, string>
            {
                ["findingId"] = finding.FindingId,
                ["agentType"] = result.AgentType.ToString(),
                ["category"] = finding.Category,
            });
    }
}
