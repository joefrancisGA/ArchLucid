using ArchLucid.Contracts.Manifest;

namespace ArchLucid.Application.Governance.AgenticAiMcp;

/// <summary>Architecture-manifest (GPI) proof for non-path AI-06 rules — thematic mapping, not runtime safety.</summary>
public static class AgenticAiMcpGoldenManifestRuleProofEvaluator
{
    private static readonly string[] AuthNeedles =
    [
        "key vault",
        "managed identity",
        "credential",
        "entra",
        "secret",
    ];

    private static readonly string[] SandboxNeedles =
    [
        "sandbox",
        "isolate",
        "container",
        "network",
        "host",
    ];

    private static readonly string[] GateNeedles =
    [
        "approval",
        "human",
        "threshold",
        "confidence",
        "review",
        "autonomy",
    ];

    private static readonly string[] AuditNeedles =
    [
        "audit",
        "log",
        "immutable",
        "correlation",
        "tool",
    ];

    public static AgenticAiMcpGoldenManifestRuleProofResult EvaluateRule(
        string ruleId,
        GoldenManifest? manifest,
        IReadOnlyList<string>? evidenceHints = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ruleId);

        if (manifest is null)
        {
            return Unproven(ruleId, "No execute manifest available for GPI proof.");
        }

        AgenticAiMcpGoldenManifestRuleProofResult heuristicResult = EvaluateRuleByPrefixHeuristics(ruleId, manifest);

        if (heuristicResult.Status == AgenticAiMcpGoldenManifestRuleProofStatus.Proven
            || heuristicResult.Status == AgenticAiMcpGoldenManifestRuleProofStatus.NotApplicable)
        {
            return heuristicResult;
        }

        if (AgenticAiMcpGoldenManifestEvidenceHintsProbe.SatisfiesAnyHint(manifest, evidenceHints))
        {
            return Proven(ruleId, "Manifest satisfies curated evidenceHints path.");
        }

        return heuristicResult;
    }

    private static AgenticAiMcpGoldenManifestRuleProofResult EvaluateRuleByPrefixHeuristics(
        string ruleId,
        GoldenManifest manifest)
    {
        string normalized = ruleId.Trim();

        if (!normalized.StartsWith("agent-", StringComparison.OrdinalIgnoreCase))
        {
            return NotApplicable(normalized, "Not an AI-06 agent rule id.");
        }

        if (normalized.StartsWith("agent-registry-", StringComparison.OrdinalIgnoreCase))
            return EvaluateRegistryRule(normalized, manifest);

        if (normalized.StartsWith("agent-auth-", StringComparison.OrdinalIgnoreCase))
            return EvaluateAuthRule(normalized, manifest);

        if (normalized.StartsWith("agent-bounds-", StringComparison.OrdinalIgnoreCase))
            return EvaluateBoundsRule(normalized, manifest);

        if (normalized.StartsWith("agent-sandbox-", StringComparison.OrdinalIgnoreCase))
            return EvaluateSandboxRule(normalized, manifest);

        if (normalized.StartsWith("agent-gate-", StringComparison.OrdinalIgnoreCase))
            return EvaluateGateRule(normalized, manifest);

        if (normalized.StartsWith("agent-audit-", StringComparison.OrdinalIgnoreCase))
            return EvaluateAuditRule(normalized, manifest);

        if (normalized.StartsWith("agent-blast-", StringComparison.OrdinalIgnoreCase))
            return EvaluateBlastRule(normalized, manifest);

        return Unproven(normalized, "No GPI proof heuristic for this rule id.");
    }

    private static AgenticAiMcpGoldenManifestRuleProofResult EvaluateRegistryRule(string ruleId, GoldenManifest manifest)
    {
        if (string.Equals(ruleId, "agent-registry-001", StringComparison.OrdinalIgnoreCase))
        {
            if (AgenticAiMcpGoldenManifestSurface.HasServiceWithPurpose(manifest)
                || AgenticAiMcpGoldenManifestSurface.HasToolLikeRelationship(manifest)
                || AgenticAiMcpGoldenManifestSurface.ChangeDescriptionOrConstraintsMention(manifest, ["tool", "mcp", "plugin"]))
            {
                return Proven(ruleId, "Tool or MCP inventory surface documented on manifest.");
            }

            return Unproven(ruleId, "Manifest lacks services with Purpose, tool-like relationships, or tool/MCP change narrative.");
        }

        if (string.Equals(ruleId, "agent-registry-002", StringComparison.OrdinalIgnoreCase))
        {
            if (AgenticAiMcpGoldenManifestSurface.HasServiceTags(manifest)
                || AgenticAiMcpGoldenManifestSurface.HasNonEmptyChangeDescription(manifest))
            {
                return Proven(ruleId, "Version or capability baseline captured in tags or change description.");
            }

            return Unproven(ruleId, "Manifest lacks service tags or change description for version pinning.");
        }

        if (string.Equals(ruleId, "agent-registry-003", StringComparison.OrdinalIgnoreCase))
        {
            if (AgenticAiMcpGoldenManifestSurface.HasRequiredControls(manifest))
                return Proven(ruleId, "Destructive tool scope referenced in governance.RequiredControls.");

            return Unproven(ruleId, "governance.RequiredControls is empty.");
        }

        if (string.Equals(ruleId, "agent-registry-004", StringComparison.OrdinalIgnoreCase))
        {
            if (AgenticAiMcpGoldenManifestSurface.HasPolicyConstraints(manifest)
                && AgenticAiMcpGoldenManifestSurface.HasServiceWithPurpose(manifest))
            {
                return Proven(ruleId, "Data handling documented in PolicyConstraints and service Purpose.");
            }

            return Unproven(ruleId, "Manifest lacks PolicyConstraints with service Purpose for data handling.");
        }

        if (string.Equals(ruleId, "agent-registry-005", StringComparison.OrdinalIgnoreCase))
        {
            if (AgenticAiMcpGoldenManifestSurface.TagsOrChangeDescriptionContain(manifest, "deprecated"))
                return Proven(ruleId, "Deprecated tools flagged in tags or change description.");

            return Unproven(ruleId, "No deprecated marker in service tags or change description.");
        }

        return EvaluateRegistryCorpusDefault(ruleId, manifest);
    }

    private static AgenticAiMcpGoldenManifestRuleProofResult EvaluateRegistryCorpusDefault(string ruleId, GoldenManifest manifest)
    {
        if (AgenticAiMcpGoldenManifestSurface.HasServiceWithPurpose(manifest)
            || AgenticAiMcpGoldenManifestSurface.HasToolLikeRelationship(manifest))
        {
            return Proven(ruleId, "Registry corpus default: tool inventory surface present.");
        }

        return Unproven(ruleId, "Registry corpus default: manifest lacks tool inventory surface.");
    }

    private static AgenticAiMcpGoldenManifestRuleProofResult EvaluateAuthRule(string ruleId, GoldenManifest manifest)
    {
        if (AgenticAiMcpGoldenManifestSurface.RequiredControlsContainAny(manifest, AuthNeedles)
            || AgenticAiMcpGoldenManifestSurface.PolicyConstraintsContainAny(manifest, AuthNeedles))
        {
            return Proven(ruleId, "Tool authentication posture documented in governance controls.");
        }

        return Unproven(ruleId, "Manifest lacks Key Vault / managed identity / credential-store narrative.");
    }

    private static AgenticAiMcpGoldenManifestRuleProofResult EvaluateBoundsRule(string ruleId, GoldenManifest manifest)
    {
        if (string.Equals(ruleId, "agent-bounds-004", StringComparison.OrdinalIgnoreCase))
        {
            if (AgenticAiMcpGoldenManifestSurface.RequiredControlsContainAny(manifest, ["approver", "approval", "destructive"]))
                return Proven(ruleId, "Named approver or destructive-action control documented.");

            return Unproven(ruleId, "Destructive operations lack approver narrative in RequiredControls.");
        }

        if (AgenticAiMcpGoldenManifestSurface.HasRequiredControls(manifest)
            || AgenticAiMcpGoldenManifestSurface.HasPolicyConstraints(manifest))
        {
            return Proven(ruleId, "Authority bounds captured in governance metadata.");
        }

        return Unproven(ruleId, "Manifest governance sections empty for bounds rules.");
    }

    private static AgenticAiMcpGoldenManifestRuleProofResult EvaluateSandboxRule(string ruleId, GoldenManifest manifest)
    {
        if (AgenticAiMcpGoldenManifestSurface.PolicyConstraintsContainAny(manifest, SandboxNeedles)
            || AgenticAiMcpGoldenManifestSurface.RequiredControlsContainAny(manifest, SandboxNeedles))
        {
            return Proven(ruleId, "Sandbox isolation posture documented.");
        }

        return Unproven(ruleId, "Manifest lacks sandbox / isolation policy narrative.");
    }

    private static AgenticAiMcpGoldenManifestRuleProofResult EvaluateGateRule(string ruleId, GoldenManifest manifest)
    {
        if (AgenticAiMcpGoldenManifestSurface.PolicyConstraintsContainAny(manifest, GateNeedles)
            || AgenticAiMcpGoldenManifestSurface.RequiredControlsContainAny(manifest, GateNeedles))
        {
            return Proven(ruleId, "Human-in-loop or escalation gate documented.");
        }

        return Unproven(ruleId, "Manifest lacks approval / threshold gate narrative.");
    }

    private static AgenticAiMcpGoldenManifestRuleProofResult EvaluateAuditRule(string ruleId, GoldenManifest manifest)
    {
        if (AgenticAiMcpGoldenManifestSurface.RequiredControlsContainAny(manifest, AuditNeedles)
            || AgenticAiMcpGoldenManifestSurface.PolicyConstraintsContainAny(manifest, AuditNeedles))
        {
            return Proven(ruleId, "Tool invocation audit posture documented.");
        }

        return Unproven(ruleId, "Manifest lacks audit / logging control narrative.");
    }

    private static AgenticAiMcpGoldenManifestRuleProofResult EvaluateBlastRule(string ruleId, GoldenManifest manifest)
    {
        if (AgenticAiMcpGoldenManifestSurface.HasNonEmptyChangeDescription(manifest)
            || AgenticAiMcpGoldenManifestSurface.HasPolicyConstraints(manifest)
            || AgenticAiMcpGoldenManifestSurface.HasRequiredControls(manifest))
        {
            return Proven(ruleId, "Blast-radius containment narrative present on manifest.");
        }

        return Unproven(ruleId, "Manifest lacks containment narrative in metadata or governance.");
    }

    private static AgenticAiMcpGoldenManifestRuleProofResult Proven(string ruleId, string reason) =>
        new()
        {
            RuleId = ruleId,
            Status = AgenticAiMcpGoldenManifestRuleProofStatus.Proven,
            Reason = reason,
        };

    private static AgenticAiMcpGoldenManifestRuleProofResult Unproven(string ruleId, string reason) =>
        new()
        {
            RuleId = ruleId,
            Status = AgenticAiMcpGoldenManifestRuleProofStatus.Unproven,
            Reason = reason,
        };

    private static AgenticAiMcpGoldenManifestRuleProofResult NotApplicable(string ruleId, string reason) =>
        new()
        {
            RuleId = ruleId,
            Status = AgenticAiMcpGoldenManifestRuleProofStatus.NotApplicable,
            Reason = reason,
        };
}