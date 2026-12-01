namespace ArchLucid.Core.Manifest;

/// <summary>
///     Builds operator-facing one-line decision excerpts for manifest summary surfaces (BDA-146).
/// </summary>
public static class ManifestDecisionSynopsisFormatter
{
    public const int DefaultMaxSynopses = 3;

    public const int MaxSynopsisLength = 200;

    /// <summary>Returns up to <paramref name="maxCount" /> synopsis lines for manifest summary cards.</summary>
    public static IReadOnlyList<string> FormatTopSynopses(
        IEnumerable<ResolvedArchitectureDecision> decisions,
        int maxCount = DefaultMaxSynopses)
    {
        if (decisions is null)
            throw new ArgumentNullException(nameof(decisions));

        if (maxCount <= 0)
            return [];

        List<string> synopses = [];

        foreach (ResolvedArchitectureDecision decision in decisions)
        {
            if (synopses.Count >= maxCount)
                break;

            if (!HasMeaningfulContent(decision))
                continue;

            string synopsis = FormatSynopsis(decision, forOperatorSummary: true);

            if (string.IsNullOrWhiteSpace(synopsis))
                continue;

            synopses.Add(synopsis);
        }

        return synopses;
    }

    /// <summary>
    ///     Legacy synopsis used for sealed commit projection and byte-for-byte artifact recovery.
    /// </summary>
    public static string FormatSynopsis(ResolvedArchitectureDecision decision) =>
        FormatSynopsis(decision, forOperatorSummary: false);

    private static string FormatSynopsis(ResolvedArchitectureDecision decision, bool forOperatorSummary)
    {
        if (decision is null)
            throw new ArgumentNullException(nameof(decision));

        string title = NormalizePart(decision.Title, forOperatorSummary);
        string option = NormalizePart(decision.SelectedOption, forOperatorSummary);

        if (title.Length > 0 && option.Length > 0)
            return Truncate($"{title}: {option}");

        if (title.Length > 0)
            return Truncate(title);

        if (forOperatorSummary && option.Length > 0)
            return Truncate(option);

        string rationale = NormalizePart(decision.Rationale, forOperatorSummary);

        if (rationale.Length > 0)
            return Truncate(rationale);

        string category = NormalizePart(decision.Category, forOperatorSummary);

        if (category.Length > 0)
            return Truncate(category);

        return "Architecture decision";
    }

    private static string NormalizePart(string? value, bool forOperatorSummary) =>
        (forOperatorSummary ? value?.ReplaceLineEndings(" ") : value)?.Trim() ?? string.Empty;

    private static bool HasMeaningfulContent(ResolvedArchitectureDecision decision)
    {
        return !string.IsNullOrWhiteSpace(decision.Title)
            || !string.IsNullOrWhiteSpace(decision.SelectedOption)
            || !string.IsNullOrWhiteSpace(decision.Rationale)
            || !string.IsNullOrWhiteSpace(decision.Category);
    }

    private static string Truncate(string value)
    {
        if (value.Length <= MaxSynopsisLength)
            return value;

        return value[..(MaxSynopsisLength - 1)].TrimEnd() + "…";
    }
}
