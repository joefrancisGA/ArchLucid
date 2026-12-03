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

            string synopsis = FormatSynopsis(decision, forOperatorSummary: true, preserveUnicodeBoundary: true);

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
        FormatSynopsis(decision, preserveUnicodeBoundary: false);

    /// <summary>Projects a sealed synopsis using the boundary behavior pinned in manifest metadata.</summary>
    public static string FormatSynopsis(ResolvedArchitectureDecision decision, bool preserveUnicodeBoundary) =>
        FormatSynopsis(decision, forOperatorSummary: false, preserveUnicodeBoundary: preserveUnicodeBoundary);

    /// <summary>Identifies when a new manifest must pin the Unicode-safe projection for later recovery.</summary>
    public static bool NeedsUnicodeBoundaryPin(ResolvedArchitectureDecision decision) =>
        !string.Equals(FormatSynopsis(decision), FormatSynopsis(decision, preserveUnicodeBoundary: true), StringComparison.Ordinal);

    private static string FormatSynopsis(
        ResolvedArchitectureDecision decision,
        bool forOperatorSummary,
        bool preserveUnicodeBoundary)
    {
        if (decision is null)
            throw new ArgumentNullException(nameof(decision));

        string title = NormalizePart(decision.Title, forOperatorSummary);
        string option = NormalizePart(decision.SelectedOption, forOperatorSummary);

        if (title.Length > 0 && option.Length > 0)
            return Truncate($"{title}: {option}", preserveUnicodeBoundary);

        if (title.Length > 0)
            return Truncate(title, preserveUnicodeBoundary);

        if (forOperatorSummary && option.Length > 0)
            return Truncate(option, preserveUnicodeBoundary);

        string rationale = NormalizePart(decision.Rationale, forOperatorSummary);

        if (rationale.Length > 0)
            return Truncate(rationale, preserveUnicodeBoundary);

        string category = NormalizePart(decision.Category, forOperatorSummary);

        if (category.Length > 0)
            return Truncate(category, preserveUnicodeBoundary);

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

    private static string Truncate(string value, bool preserveUnicodeBoundary)
    {
        if (value.Length <= MaxSynopsisLength)
            return value;

        int cut = MaxSynopsisLength - 1;

        // Unmarked sealed manifests still use the legacy cut to reproduce existing artifact bytes.
        if (preserveUnicodeBoundary && char.IsSurrogatePair(value, cut - 1))
            cut--;

        return value[..cut].TrimEnd() + "…";
    }
}
