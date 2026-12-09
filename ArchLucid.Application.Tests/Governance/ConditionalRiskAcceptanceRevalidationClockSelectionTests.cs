using ArchLucid.Application.Governance;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ConditionalRiskAcceptanceRevalidationClockSelectionTests
{
    private static readonly ProjectScopeKey Scope =
        ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    [Fact]
    public async Task Clock_checkpoint_selects_bindings_at_or_past_expiry_tick_with_empty_change_set()
    {
        Guid expiredBound = Guid.NewGuid();
        Guid stillValid = Guid.NewGuid();
        InMemoryConditionalRiskAcceptanceRevalidationIndexStore store = new();

        await store.ReplaceProjectScopeAsync(
            Scope,
            [
                ConditionalRiskAcceptanceRevalidationBindingRows.FromSelectorBinding(
                    new ConditionalRiskAcceptanceRevalidationSelector.Binding(
                        expiredBound.ToString("D"),
                        "finding-a",
                        "control-a",
                        Guid.NewGuid().ToString("D"),
                        ["edge-a"],
                        ExpiresAtTick: 10,
                        PolicyRevision: "p1")),
                ConditionalRiskAcceptanceRevalidationBindingRows.FromSelectorBinding(
                    new ConditionalRiskAcceptanceRevalidationSelector.Binding(
                        stillValid.ToString("D"),
                        "finding-b",
                        "control-b",
                        Guid.NewGuid().ToString("D"),
                        ["edge-b"],
                        ExpiresAtTick: 20,
                        PolicyRevision: "p1")),
            ]);

        ConditionalRiskAcceptanceRevalidationCoordinator coordinator = new(
            store,
            new PassThroughConditionalRiskAcceptanceRevalidationChangeExpander());

        IReadOnlyList<Guid> selected = await coordinator.SelectRiskExceptionIdsAsync(
            Scope,
            ConditionalRiskAcceptanceRevalidationClockChangeAdapter.FromClockCheckpoint(atTickUtc: 10),
            CancellationToken.None);

        selected.Should().ContainSingle().Which.Should().Be(expiredBound);
    }
}