using ArchLucid.Application.Governance;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ConditionalRiskAcceptanceRevalidationIncompleteLineageSelectionTests
{
    private static readonly ProjectScopeKey Scope =
        ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    [Fact]
    public async Task Incomplete_lineage_widens_to_all_bindings_without_touches()
    {
        Guid first = Guid.NewGuid();
        Guid second = Guid.NewGuid();
        InMemoryConditionalRiskAcceptanceRevalidationIndexStore store = new();

        await store.ReplaceProjectScopeAsync(
            Scope,
            [
                ConditionalRiskAcceptanceRevalidationBindingRows.FromSelectorBinding(
                    new ConditionalRiskAcceptanceRevalidationSelector.Binding(
                        first.ToString("D"), "finding-a", "control-a", Guid.NewGuid().ToString("D"), ["edge-a"], 100, "p1")),
                ConditionalRiskAcceptanceRevalidationBindingRows.FromSelectorBinding(
                    new ConditionalRiskAcceptanceRevalidationSelector.Binding(
                        second.ToString("D"), "finding-b", "control-b", Guid.NewGuid().ToString("D"), ["edge-b"], 100, "p1")),
            ]);

        ConditionalRiskAcceptanceRevalidationCoordinator coordinator = new(
            store,
            new PassThroughConditionalRiskAcceptanceRevalidationChangeExpander());

        IReadOnlyList<Guid> selected = await coordinator.SelectRiskExceptionIdsAsync(
            Scope,
            new ConditionalRiskAcceptanceRevalidationSelector.ChangeSet(
                TouchedFindings: [],
                TouchedControls: [],
                TouchedResources: [],
                TouchedSurfaceTokens: [],
                CurrentPolicyRevision: null,
                AtTick: 0,
                IncompleteLineage: true),
            CancellationToken.None);

        selected.Should().BeEquivalentTo([first, second]);
    }
}