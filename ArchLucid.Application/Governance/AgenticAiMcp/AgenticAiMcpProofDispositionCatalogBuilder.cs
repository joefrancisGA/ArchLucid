using ArchLucid.Application.Governance.DefaultPolicyPacks;
using ArchLucid.Contracts.Governance.PolicyPacks;

namespace ArchLucid.Application.Governance.AgenticAiMcp;

public static class AgenticAiMcpProofDispositionCatalogBuilder
{
    public static AgenticAiMcpProofDispositionCatalogResponse? TryBuild()
    {
        AgenticAiMcpCuratedRulesFileDocument? curated = AgenticAiMcpBundledCuratedRulesCatalog.TryGetBundled();

        if (curated?.Rules is not { Count: > 0 } rules)
            return null;

        List<AgenticAiMcpProofDispositionRow> rows = [];

        foreach (AgenticAiMcpCuratedRulesFileRule rule in rules)
        {
            if (rule?.Id is null)
                continue;

            rows.Add(BuildRow(rule));
        }

        rows.Sort(static (left, right) => string.Compare(left.RuleId, right.RuleId, StringComparison.OrdinalIgnoreCase));

        return new AgenticAiMcpProofDispositionCatalogResponse
        {
            PackDisplayName = DefaultPolicyPackCatalog.AgenticAiMcpDisplayName,
            FrameworkMappingDisclaimer = curated.Pack?.FrameworkMappingDisclaimer?.Trim(),
            Rules = rows,
        };
    }

    private static AgenticAiMcpProofDispositionRow BuildRow(AgenticAiMcpCuratedRulesFileRule rule)
    {
        string ruleId = rule.Id!.Trim();

        if (rule.SecureNowPathEvidence is AgenticAiMcpCuratedRulesFilePathEvidence pathEvidence)
        {
            return new AgenticAiMcpProofDispositionRow
            {
                RuleId = ruleId,
                Title = rule.Title?.Trim(),
                Severity = rule.Severity?.Trim(),
                ProofKind = "SecureNowPath",
                SatisfactionSummary = BuildPathSatisfactionSummary(pathEvidence),
            };
        }

        return new AgenticAiMcpProofDispositionRow
        {
            RuleId = ruleId,
            Title = rule.Title?.Trim(),
            Severity = rule.Severity?.Trim(),
            ProofKind = "GoldenManifest",
            SatisfactionSummary = BuildManifestSatisfactionSummary(rule),
        };
    }

    private static string BuildPathSatisfactionSummary(AgenticAiMcpCuratedRulesFilePathEvidence pathEvidence)
    {
        List<string> parts = [];

        if (!string.IsNullOrWhiteSpace(pathEvidence.OperationalFindingMetadataKey))
        {
            parts.Add(
                $"Open or recurred SecureNow operational finding with metadata '{pathEvidence.OperationalFindingMetadataKey.Trim()}'.");
        }

        if (pathEvidence.RequiresCitedPathId)
            parts.Add("Finding must cite PathId.");

        if (pathEvidence.ConfigurationEvidenceAloneInsufficient)
        {
            parts.Add(
                "Static configuration (including content-safety filters) alone does not satisfy this rule; inventory-backed operational path evidence is required at pre-finalize.");
        }

        if (parts.Count == 0)
            return "SecureNow operational path proof at pre-finalize.";

        return string.Join(" ", parts);
    }

    private static string BuildManifestSatisfactionSummary(AgenticAiMcpCuratedRulesFileRule rule)
    {
        int hintCount = rule.EvidenceHints?.Count ?? 0;

        if (hintCount > 0)
        {
            return
                $"Execute GoldenManifest GPI proof (prefix heuristics, then any of {hintCount} curated evidenceHints paths) at pre-finalize.";
        }

        return "Execute GoldenManifest GPI proof (prefix heuristics) at pre-finalize.";
    }
}