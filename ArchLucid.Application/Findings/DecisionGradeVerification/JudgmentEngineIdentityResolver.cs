using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Findings.DecisionGradeVerification;

namespace ArchLucid.Application.Findings.DecisionGradeVerification;

/// <summary>
///     Resolves generator/critic/escalation catalog lineage and whether independent review labels are allowed (TB-2407).
/// </summary>
public static class JudgmentEngineIdentityResolver
{
    public static JudgmentEngineIdentity Resolve(Finding finding)
    {
        ArgumentNullException.ThrowIfNull(finding);

        string generatorType = finding.EngineType.Trim();
        string? generatorAlias = ReadProperty(finding, FindingPropertyKeys.GeneratorEngineCatalogAlias);
        string? criticId = ReadProperty(finding, FindingPropertyKeys.CriticEngineId);
        string? criticAlias = ReadProperty(finding, FindingPropertyKeys.CriticEngineCatalogAlias);
        string? escalationAlias = ReadProperty(finding, FindingPropertyKeys.EscalationEngineCatalogAlias);

        bool criticDistinct = IsDistinctPair(generatorType, generatorAlias, criticId, criticAlias);
        bool escalationDistinct = IsDistinctPair(generatorType, generatorAlias, generatorType, escalationAlias);

        string label = BuildBuyerLabel(generatorAlias, criticAlias, escalationAlias, criticDistinct, escalationDistinct);

        return new JudgmentEngineIdentity(
            finding.FindingId,
            generatorType,
            generatorAlias,
            criticId,
            criticAlias,
            escalationAlias,
            criticDistinct,
            escalationDistinct,
            label);
    }

    internal static bool IsDistinctPair(
        string generatorEngineType,
        string? generatorCatalogAlias,
        string? otherEngineId,
        string? otherCatalogAlias)
    {
        if (!string.IsNullOrWhiteSpace(generatorCatalogAlias) && !string.IsNullOrWhiteSpace(otherCatalogAlias))
        {
            return !string.Equals(generatorCatalogAlias.Trim(), otherCatalogAlias.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        if (!string.IsNullOrWhiteSpace(otherEngineId))
        {
            return !string.Equals(otherEngineId.Trim(), generatorEngineType.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        return false;
    }

    private static string BuildBuyerLabel(
        string? generatorAlias,
        string? criticAlias,
        string? escalationAlias,
        bool criticDistinct,
        bool escalationDistinct)
    {
        List<string> parts = [];

        if (!string.IsNullOrWhiteSpace(generatorAlias))
        {
            parts.Add($"generator alias {generatorAlias.Trim()}");
        }

        if (!string.IsNullOrWhiteSpace(criticAlias))
        {
            parts.Add(criticDistinct
                ? $"critic alias {criticAlias.Trim()} (distinct engine)"
                : $"critic alias {criticAlias.Trim()} (same engine as generator — model self-check)");
        }

        if (!string.IsNullOrWhiteSpace(escalationAlias))
        {
            parts.Add(escalationDistinct
                ? $"escalation alias {escalationAlias.Trim()} (distinct engine)"
                : $"escalation alias {escalationAlias.Trim()} (same engine as generator — model self-check)");
        }

        if (parts.Count == 0)
        {
            return "Engine catalog lineage was not stored on this finding.";
        }

        return string.Join("; ", parts);
    }

    private static string? ReadProperty(Finding finding, string key) =>
        finding.Properties.TryGetValue(key, out string? value) && !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : null;
}