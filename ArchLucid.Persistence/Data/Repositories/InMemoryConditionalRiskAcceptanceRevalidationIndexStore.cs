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
}