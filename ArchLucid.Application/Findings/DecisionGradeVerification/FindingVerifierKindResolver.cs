using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Findings.DecisionGradeVerification;
using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Application.Findings.DecisionGradeVerification;

/// <summary>
///     Classifies the checker for a finding. An explicit property wins over engine-name heuristics.
/// </summary>
public static class FindingVerifierKindResolver
{
    public static FindingVerifierRecord Resolve(Finding finding)
    {
        ArgumentNullException.ThrowIfNull(finding);

        FindingVerifierKind kind = ResolveKind(finding);

        return new FindingVerifierRecord(finding.FindingId, kind, BuyerLabel(kind));
    }

    public static string BuyerLabel(FindingVerifierKind kind) =>
        kind switch
        {
            FindingVerifierKind.ModelSelfCheck => "Model self-check (not an independent verifier)",
            FindingVerifierKind.IndependentModel => "Independent model",
            FindingVerifierKind.DeterministicRule => "Deterministic rule",
            FindingVerifierKind.InventoryOrIacMatch => "Inventory or IaC match",
            FindingVerifierKind.HumanApproval => "Human approval",
            _ => "Not independently verified",
        };

    private static FindingVerifierKind ResolveKind(Finding finding)
    {
        if (TryReadExplicitKind(finding, out FindingVerifierKind explicitKind))
        {
            return explicitKind;
        }

        if (HasText(finding, FindingPropertyKeys.HumanApprovalId))
        {
            return FindingVerifierKind.HumanApproval;
        }

        if (EngineContains(finding, "inventory") || EngineContains(finding, "orphan")
            || EngineContains(finding, "iac") || EngineContains(finding, "terraform"))
        {
            return FindingVerifierKind.InventoryOrIacMatch;
        }

        if (HasStructurallyIndependentCritic(finding))
        {
            return FindingVerifierKind.IndependentModel;
        }

        if (EngineContains(finding, "policy") || EngineContains(finding, "rule") || EngineContains(finding, "deterministic"))
        {
            return FindingVerifierKind.DeterministicRule;
        }

        if (HasAgentTrace(finding) || EngineContains(finding, "agent"))
        {
            return FindingVerifierKind.ModelSelfCheck;
        }

        // No model trace means the finding came from a deterministic pipeline, not an unverified model.
        return FindingVerifierKind.DeterministicRule;
    }

    private static bool TryReadExplicitKind(Finding finding, out FindingVerifierKind kind)
    {
        kind = FindingVerifierKind.Unverified;

        if (!finding.Properties.TryGetValue(FindingPropertyKeys.VerifierKind, out string? raw)
            || string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        if (!DefinedEnum.TryParse(raw.Trim(), ignoreCase: true, out kind))
        {
            return false;
        }

        return true;
    }

    private static bool HasStructurallyIndependentCritic(Finding finding)
    {
        string? generatorAlias = ReadTrimmedProperty(finding, FindingPropertyKeys.GeneratorEngineCatalogAlias);
        string? criticId = ReadTrimmedProperty(finding, FindingPropertyKeys.CriticEngineId);
        string? criticAlias = ReadTrimmedProperty(finding, FindingPropertyKeys.CriticEngineCatalogAlias);

        if (string.IsNullOrWhiteSpace(criticId) && string.IsNullOrWhiteSpace(criticAlias))
        {
            return false;
        }

        return JudgmentEngineIdentityResolver.IsDistinctPair(
            finding.EngineType.Trim(),
            generatorAlias,
            criticId,
            criticAlias);
    }

    private static string? ReadTrimmedProperty(Finding finding, string key) =>
        finding.Properties.TryGetValue(key, out string? value) && !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : null;

    private static bool HasAgentTrace(Finding finding) =>
        !string.IsNullOrWhiteSpace(finding.AgentExecutionTraceId);

    private static bool HasText(Finding finding, string key) =>
        finding.Properties.TryGetValue(key, out string? value) && !string.IsNullOrWhiteSpace(value);

    private static bool EngineContains(Finding finding, string token) =>
        finding.EngineType.Contains(token, StringComparison.OrdinalIgnoreCase);
}
