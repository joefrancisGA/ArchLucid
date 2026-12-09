namespace ArchLucid.Application.InfraEvidence.OperationalImpact;

/// <summary>Parses FND-148 graph-preview query options shared by run and snapshot routes.</summary>
public static class OperationalDependencyConcentrationGraphPreviewQuery
{
    public static int NormalizeContingencyBudget(int maxContingencies) =>
        maxContingencies <= 0
            ? OperationalDependencyConcentrationGraphScenarioBuilder.DefaultMaxContingencies
            : Math.Min(maxContingencies, 24);

    public static bool TryParseExplicitN2Pairs(
        string? raw,
        out IReadOnlyList<IReadOnlyList<string>> pairs,
        out string? failure)
    {
        pairs = [];
        failure = null;

        if (string.IsNullOrWhiteSpace(raw))
        {
            return true;
        }

        List<IReadOnlyList<string>> parsed = [];

        foreach (string segment in raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            string[] tokens = segment.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            if (tokens.Length != 2 || tokens.Any(static token => string.IsNullOrWhiteSpace(token)))
            {
                failure = "Each n2UnavailablePairs entry must be two node ids joined by '|'.";
                return false;
            }

            parsed.Add(tokens.Order(StringComparer.Ordinal).ToList());
        }

        if (parsed.Count > 8)
        {
            failure = "At most eight explicit N-2 pair contingencies are allowed.";
            return false;
        }

        pairs = parsed;
        return true;
    }
}