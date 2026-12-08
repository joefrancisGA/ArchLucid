using ArchLucid.Core.Scoping;

namespace ArchLucid.Persistence.Data.Repositories;

/// <summary>Process-local FND-137 index for in-memory and tests.</summary>
public sealed class InMemoryConditionalRiskAcceptanceRevalidationIndexStore : IConditionalRiskAcceptanceRevalidationIndexStore
{
    private readonly Dictionary<ProjectScopeKey, IReadOnlyList<ConditionalRiskAcceptanceRevalidationBindingRow>> byScope = new();

    public Task ReplaceProjectScopeAsync(
        ProjectScopeKey scope,
        IReadOnlyList<ConditionalRiskAcceptanceRevalidationBindingRow> bindings,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(bindings);

        byScope[scope] = bindings.ToList();

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<ConditionalRiskAcceptanceRevalidationBindingRow>> ListBindingsAsync(
        ProjectScopeKey scope,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(scope);

        if (!byScope.TryGetValue(scope, out IReadOnlyList<ConditionalRiskAcceptanceRevalidationBindingRow>? bindings))
            return Task.FromResult<IReadOnlyList<ConditionalRiskAcceptanceRevalidationBindingRow>>([]);

        return Task.FromResult(bindings);
    }

    public Task<IReadOnlyList<ConditionalRiskAcceptanceRevalidationBindingRow>> ListBindingsForTouchesAsync(
        ProjectScopeKey scope,
        IReadOnlyList<string> touchedFindingIds,
        IReadOnlyList<string> touchedControlIds,
        IReadOnlyList<string> touchedResourceIds,
        IReadOnlyList<string> touchedSurfaceTokens,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(touchedFindingIds);
        ArgumentNullException.ThrowIfNull(touchedControlIds);
        ArgumentNullException.ThrowIfNull(touchedResourceIds);
        ArgumentNullException.ThrowIfNull(touchedSurfaceTokens);

        if (!byScope.TryGetValue(scope, out IReadOnlyList<ConditionalRiskAcceptanceRevalidationBindingRow>? bindings))
            return Task.FromResult<IReadOnlyList<ConditionalRiskAcceptanceRevalidationBindingRow>>([]);

        HashSet<string> findings = ToSet(touchedFindingIds);
        HashSet<string> controls = ToSet(touchedControlIds);
        HashSet<string> resources = ToSet(touchedResourceIds, StringComparer.OrdinalIgnoreCase);
        HashSet<string> surfaces = ToSet(touchedSurfaceTokens);

        List<ConditionalRiskAcceptanceRevalidationBindingRow> matched = new();

        foreach (ConditionalRiskAcceptanceRevalidationBindingRow binding in bindings)
        {
            if (findings.Contains(binding.FindingId)
                || controls.Contains(binding.ControlId)
                || resources.Contains(binding.ResourceId.ToString("D"))
                || binding.SurfaceTokens.Any(surfaces.Contains))
            {
                matched.Add(binding);
            }
        }

        return Task.FromResult<IReadOnlyList<ConditionalRiskAcceptanceRevalidationBindingRow>>(matched);
    }

    private static HashSet<string> ToSet(IReadOnlyList<string> values, StringComparer? comparer = null)
    {
        StringComparer effective = comparer ?? StringComparer.Ordinal;

        return new HashSet<string>(
            values.Where(static value => !string.IsNullOrWhiteSpace(value)).Select(static value => value.Trim()),
            effective);
    }
}