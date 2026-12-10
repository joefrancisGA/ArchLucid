namespace ArchLucid.Application.Governance;

/// <summary>
/// FND-137 offline selector for which conditional acceptances must be revalidated after a change set.
/// Conservatively widens when lineage is incomplete; does not mutate approvals or reopen reviews itself.
/// </summary>
public static class ConditionalRiskAcceptanceRevalidationSelector
{
    public sealed record Binding(
        string AcceptanceId,
        string FindingId,
        string ControlId,
        string ResourceId,
        IReadOnlyList<string> SurfaceTokens,
        int ExpiresAtTick,
        string PolicyRevision);

    public sealed record ChangeSet(
        IReadOnlyList<string> TouchedFindings,
        IReadOnlyList<string> TouchedControls,
        IReadOnlyList<string> TouchedResources,
        IReadOnlyList<string> TouchedSurfaceTokens,
        string? CurrentPolicyRevision,
        int AtTick,
        bool IncompleteLineage,
        IReadOnlyList<string>? ConfirmedResourceReplacements = null);

    public static IReadOnlyList<string> Select(IReadOnlyList<Binding> bindings, ChangeSet changes)
    {
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(changes);

        HashSet<string> findings = ToSet(changes.TouchedFindings);
        HashSet<string> controls = ToSet(changes.TouchedControls);
        HashSet<string> resources = ToSet(changes.TouchedResources);
        HashSet<string> surfaces = ToSet(changes.TouchedSurfaceTokens);
        HashSet<string> replacements = ToSet(changes.ConfirmedResourceReplacements ?? []);

        List<string> selected = new();
        foreach (Binding binding in bindings)
        {
            if (changes.IncompleteLineage
                || changes.AtTick >= binding.ExpiresAtTick
                || PolicyDrifted(binding.PolicyRevision, changes.CurrentPolicyRevision)
                || findings.Contains(binding.FindingId)
                || controls.Contains(binding.ControlId)
                || resources.Contains(binding.ResourceId)
                || replacements.Contains(binding.ResourceId)
                || binding.SurfaceTokens.Any(surfaces.Contains))
            {
                selected.Add(binding.AcceptanceId);
            }
        }

        selected.Sort(StringComparer.Ordinal);
        return selected;
    }

    private static bool PolicyDrifted(string pinned, string? current) =>
        current is not null && !string.Equals(pinned, current, StringComparison.Ordinal);

    private static HashSet<string> ToSet(IReadOnlyList<string> values) =>
        new(values.Where(static value => !string.IsNullOrWhiteSpace(value)), StringComparer.Ordinal);
}
