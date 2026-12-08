namespace ArchLucid.Application.Governance;

internal static class ConditionalRiskAcceptanceRevalidationControlChangeAdapter
{
    internal static ConditionalRiskAcceptanceRevalidationSelector.ChangeSet FromControlTouches(
        IReadOnlyList<string> touchedControlIds,
        int atTickUtc,
        string? currentPolicyRevision,
        bool incompleteLineage = false) =>
        new(
            TouchedFindings: [],
            TouchedControls: Normalize(touchedControlIds),
            TouchedResources: [],
            TouchedSurfaceTokens: [],
            CurrentPolicyRevision: currentPolicyRevision,
            AtTick: atTickUtc,
            IncompleteLineage: incompleteLineage);

    private static IReadOnlyList<string> Normalize(IReadOnlyList<string> values) =>
        values
            .Where(static value => !string.IsNullOrWhiteSpace(value))
            .Select(static value => value.Trim())
            .Distinct(StringComparer.Ordinal)
            .OrderBy(static value => value, StringComparer.Ordinal)
            .ToArray();
}