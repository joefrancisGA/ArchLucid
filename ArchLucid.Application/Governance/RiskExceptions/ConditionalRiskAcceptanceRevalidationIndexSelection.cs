namespace ArchLucid.Application.Governance;

internal static class ConditionalRiskAcceptanceRevalidationIndexSelection
{
    internal static IReadOnlyList<ConditionalRiskAcceptanceRevalidationSelector.Binding> SelectCandidateBindings(
        IReadOnlyList<ConditionalRiskAcceptanceRevalidationSelector.Binding> bindings,
        ConditionalRiskAcceptanceRevalidationSelector.ChangeSet changes)
    {
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(changes);

        if (bindings.Count == 0)
            return [];

        if (changes.IncompleteLineage
            || changes.CurrentPolicyRevision is not null
            || changes.AtTick > 0)
            return bindings;

        if (ConditionalRiskAcceptanceRevalidationEquivalence.IsNonMaterialChange(changes))
        {
            if (changes.AtTick == 0)
                return [];

            return bindings;
        }

        Dictionary<string, HashSet<string>> byFinding = new(StringComparer.Ordinal);
        Dictionary<string, HashSet<string>> byControl = new(StringComparer.Ordinal);
        Dictionary<string, HashSet<string>> byResource = new(StringComparer.Ordinal);
        Dictionary<string, HashSet<string>> bySurface = new(StringComparer.Ordinal);
        Dictionary<string, ConditionalRiskAcceptanceRevalidationSelector.Binding> byAcceptanceId =
            new(StringComparer.Ordinal);

        foreach (ConditionalRiskAcceptanceRevalidationSelector.Binding binding in bindings)
        {
            AddReverse(byFinding, binding.FindingId, binding.AcceptanceId);
            AddReverse(byControl, binding.ControlId, binding.AcceptanceId);
            AddReverse(byResource, binding.ResourceId, binding.AcceptanceId);

            foreach (string surface in binding.SurfaceTokens)
                AddReverse(bySurface, surface, binding.AcceptanceId);

            byAcceptanceId[binding.AcceptanceId] = binding;
        }

        HashSet<string> acceptanceIds = new(StringComparer.Ordinal);

        foreach (string finding in changes.TouchedFindings)
            AddAcceptanceIds(acceptanceIds, byFinding, finding);

        foreach (string control in changes.TouchedControls)
            AddAcceptanceIds(acceptanceIds, byControl, control);

        foreach (string resource in changes.TouchedResources)
            AddAcceptanceIds(acceptanceIds, byResource, resource);

        foreach (string surface in changes.TouchedSurfaceTokens)
            AddAcceptanceIds(acceptanceIds, bySurface, surface);

        if (acceptanceIds.Count == 0)
            return bindings;

        List<ConditionalRiskAcceptanceRevalidationSelector.Binding> candidates = new();

        foreach (string acceptanceId in acceptanceIds)
        {
            if (byAcceptanceId.TryGetValue(acceptanceId, out ConditionalRiskAcceptanceRevalidationSelector.Binding? binding))
                candidates.Add(binding);
        }

        candidates.Sort(static (left, right) => string.CompareOrdinal(left.AcceptanceId, right.AcceptanceId));

        return candidates;
    }

    private static void AddReverse(Dictionary<string, HashSet<string>> reverse, string key, string acceptanceId)
    {
        if (string.IsNullOrWhiteSpace(key))
            return;

        if (!reverse.TryGetValue(key, out HashSet<string>? set))
        {
            set = new HashSet<string>(StringComparer.Ordinal);
            reverse[key] = set;
        }

        set.Add(acceptanceId);
    }

    private static void AddAcceptanceIds(HashSet<string> target, Dictionary<string, HashSet<string>> reverse, string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return;

        if (!reverse.TryGetValue(key, out HashSet<string>? set))
            return;

        foreach (string acceptanceId in set)
            target.Add(acceptanceId);
    }
}