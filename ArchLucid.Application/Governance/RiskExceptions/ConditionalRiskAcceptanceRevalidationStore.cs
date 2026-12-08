using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Governance;

/// <summary>Scoped in-memory reverse index for conditional acceptances pending durable SQL (FND-137).</summary>
public sealed class ConditionalRiskAcceptanceRevalidationStore
{
    private readonly Dictionary<ProjectScopeKey, ScopeIndex> indexes = new();

    public void ReplaceScope(ProjectScopeKey scope, IReadOnlyList<ConditionalRiskAcceptanceRevalidationSelector.Binding> bindings)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(bindings);

        indexes[scope] = ScopeIndex.Build(bindings);
    }

    public void Upsert(ProjectScopeKey scope, ConditionalRiskAcceptanceRevalidationSelector.Binding binding)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(binding);

        if (!indexes.TryGetValue(scope, out ScopeIndex? index))
        {
            indexes[scope] = ScopeIndex.Build([binding]);

            return;
        }

        indexes[scope] = index.WithUpsert(binding);
    }

    public void Remove(ProjectScopeKey scope, string acceptanceId)
    {
        ArgumentNullException.ThrowIfNull(scope);

        if (!indexes.TryGetValue(scope, out ScopeIndex? index))
            return;

        ScopeIndex narrowed = index.WithRemove(acceptanceId);

        if (narrowed.Bindings.Count == 0)
            indexes.Remove(scope);
        else
            indexes[scope] = narrowed;
    }

    internal IReadOnlyList<ConditionalRiskAcceptanceRevalidationSelector.Binding> GetBindings(
        ProjectScopeKey scope,
        ConditionalRiskAcceptanceRevalidationSelector.ChangeSet changes)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(changes);

        if (!indexes.TryGetValue(scope, out ScopeIndex? index))
            return [];

        return index.SelectCandidateBindings(changes);
    }

    private sealed class ScopeIndex
    {
        internal IReadOnlyList<ConditionalRiskAcceptanceRevalidationSelector.Binding> Bindings { get; }

        private readonly Dictionary<string, HashSet<string>> byFinding;
        private readonly Dictionary<string, HashSet<string>> byControl;
        private readonly Dictionary<string, HashSet<string>> byResource;
        private readonly Dictionary<string, HashSet<string>> bySurface;
        private readonly Dictionary<string, ConditionalRiskAcceptanceRevalidationSelector.Binding> byAcceptanceId;

        private ScopeIndex(
            IReadOnlyList<ConditionalRiskAcceptanceRevalidationSelector.Binding> bindings,
            Dictionary<string, HashSet<string>> byFinding,
            Dictionary<string, HashSet<string>> byControl,
            Dictionary<string, HashSet<string>> byResource,
            Dictionary<string, HashSet<string>> bySurface,
            Dictionary<string, ConditionalRiskAcceptanceRevalidationSelector.Binding> byAcceptanceId)
        {
            Bindings = bindings;
            this.byFinding = byFinding;
            this.byControl = byControl;
            this.byResource = byResource;
            this.bySurface = bySurface;
            this.byAcceptanceId = byAcceptanceId;
        }

        internal static ScopeIndex Build(IReadOnlyList<ConditionalRiskAcceptanceRevalidationSelector.Binding> bindings)
        {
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

            return new ScopeIndex(bindings, byFinding, byControl, byResource, bySurface, byAcceptanceId);
        }

        internal ScopeIndex WithUpsert(ConditionalRiskAcceptanceRevalidationSelector.Binding binding)
        {
            if (byAcceptanceId.ContainsKey(binding.AcceptanceId))
            {
                ScopeIndex without = WithRemove(binding.AcceptanceId);

                return without.WithUpsert(binding);
            }

            List<ConditionalRiskAcceptanceRevalidationSelector.Binding> next = Bindings.ToList();
            next.Add(binding);

            return Build(next);
        }

        internal ScopeIndex WithRemove(string acceptanceId)
        {
            List<ConditionalRiskAcceptanceRevalidationSelector.Binding> next =
                Bindings.Where(row => row.AcceptanceId != acceptanceId).ToList();

            return Build(next);
        }

        internal IReadOnlyList<ConditionalRiskAcceptanceRevalidationSelector.Binding> SelectCandidateBindings(
            ConditionalRiskAcceptanceRevalidationSelector.ChangeSet changes)
        {
            if (changes.IncompleteLineage
                || changes.CurrentPolicyRevision is not null
                || changes.AtTick > 0)
                return Bindings;

            if (ConditionalRiskAcceptanceRevalidationEquivalence.IsNonMaterialChange(changes))
            {
                if (changes.AtTick == 0)
                    return [];

                return Bindings;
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
                return Bindings;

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
}