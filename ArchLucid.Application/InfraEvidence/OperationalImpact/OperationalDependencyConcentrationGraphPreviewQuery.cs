using ArchLucid.Contracts.InfraEvidence;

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

    public static bool TryMapExplicitContingencies(
        IReadOnlyList<OperationalDependencyConcentrationPreviewContingency> rows,
        out IReadOnlyList<IReadOnlyList<string>> pairs,
        out string? failure)
    {
        pairs = [];
        failure = null;

        if (rows.Count == 0)
        {
            return true;
        }

        if (rows.Count > 8)
        {
            failure = "At most eight explicit contingencies are allowed.";
            return false;
        }

        List<IReadOnlyList<string>> parsed = [];

        foreach (OperationalDependencyConcentrationPreviewContingency row in rows)
        {
            if (row.UnavailableDependencyIds.Count is < 1 or > 2)
            {
                failure = "Each explicit contingency must list one or two dependency ids.";
                return false;
            }

            if (row.UnavailableDependencyIds.Any(static id => string.IsNullOrWhiteSpace(id)))
            {
                failure = "Each explicit contingency dependency id must be non-empty.";
                return false;
            }

            parsed.Add(row.UnavailableDependencyIds.Order(StringComparer.Ordinal).ToList());
        }

        pairs = parsed;
        return true;
    }

    public static bool TryValidateOptions(
        OperationalDependencyConcentrationGraphPreviewOptions options,
        out int contingencyBudget,
        out bool includeAutoN2,
        out IReadOnlyList<IReadOnlyList<string>> explicitPairs,
        out string? failure)
    {
        ArgumentNullException.ThrowIfNull(options);
        explicitPairs = [];
        includeAutoN2 = options.IncludeAutoN2Contingencies;

        if (options.MaxContingencies > 24)
        {
            failure = "maxContingencies cannot exceed 24.";
            contingencyBudget = 0;
            return false;
        }

        if (!TryMapExplicitContingencies(options.ExplicitContingencies, out explicitPairs, out failure))
        {
            contingencyBudget = 0;
            return false;
        }

        contingencyBudget = NormalizeContingencyBudget(options.MaxContingencies);
        failure = null;
        return true;
    }
}