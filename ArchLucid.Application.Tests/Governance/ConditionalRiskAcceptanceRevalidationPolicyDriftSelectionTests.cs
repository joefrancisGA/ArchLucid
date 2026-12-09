using ArchLucid.Application.Governance;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ConditionalRiskAcceptanceRevalidationPolicyDriftSelectionTests
{
    private static readonly ProjectScopeKey Scope =
        ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    [Fact]
    public async Task Policy_revision_drift_selects_mismatched_binding_without_touches()
    {
        Guid drifted = Guid.NewGuid();
        InMemoryConditionalRiskAcceptanceRevalidationIndexStore store = new();

        await store.ReplaceProjectScopeAsync(
            Scope,
            [
                ConditionalRiskAcceptanceRevalidationBindingRows.FromSelectorBinding(
                    new ConditionalRiskAcceptanceRevalidationSelector.Binding(
                        drifted.ToString("D"),
                        "finding-a",
                        "control-a",
                        Guid.NewGuid().ToString("D"),
                        ["edge-a"],
                        ExpiresAtTick: 100,
                        PolicyRevision: "p-old")),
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
                CurrentPolicyRevision: "p-new",
                AtTick: 0,
                IncompleteLineage: false),
            CancellationToken.None);

        selected.Should().ContainSingle().Which.Should().Be(drifted);
    }
}