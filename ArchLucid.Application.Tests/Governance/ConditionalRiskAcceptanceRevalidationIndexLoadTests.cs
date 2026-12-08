using ArchLucid.Application.Governance;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ConditionalRiskAcceptanceRevalidationIndexLoadTests
{
    private static readonly ProjectScopeKey Scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    [Fact]
    public async Task ListBindingsForTouches_returns_only_matching_rows()
    {
        Guid primary = Guid.NewGuid();
        Guid other = Guid.NewGuid();
        InMemoryConditionalRiskAcceptanceRevalidationIndexStore store = new();

        await store.ReplaceProjectScopeAsync(
            Scope,
            [
                new(primary, "finding-a", "control-a", Guid.NewGuid(), ["edge-a"], DateTimeOffset.UtcNow.AddDays(3), "p1"),
                new(other, "finding-b", "control-b", Guid.NewGuid(), ["edge-b"], DateTimeOffset.UtcNow.AddDays(3), "p1"),
            ]);

        IReadOnlyList<ConditionalRiskAcceptanceRevalidationBindingRow> rows =
            await store.ListBindingsForTouchesAsync(Scope, ["finding-a"], [], [], [], CancellationToken.None);

        rows.Should().ContainSingle().Which.RiskExceptionId.Should().Be(primary);
    }

    [Fact]
    public async Task Coordinator_uses_touch_narrowing_when_policy_clock_and_lineage_are_inert()
    {
        Guid primary = Guid.NewGuid();
        InMemoryConditionalRiskAcceptanceRevalidationIndexStore store = new();

        await store.ReplaceProjectScopeAsync(
            Scope,
            [
                ConditionalRiskAcceptanceRevalidationBindingRows.FromSelectorBinding(
                    new ConditionalRiskAcceptanceRevalidationSelector.Binding(
                        primary.ToString("D"), "finding-a", "control-a", Guid.NewGuid().ToString("D"), ["edge-a"], 100, "p1")),
            ]);

        ConditionalRiskAcceptanceRevalidationCoordinator coordinator = new(
            store,
            new PassThroughConditionalRiskAcceptanceRevalidationChangeExpander());

        IReadOnlyList<Guid> selected = await coordinator.SelectRiskExceptionIdsAsync(
            Scope,
            new ConditionalRiskAcceptanceRevalidationSelector.ChangeSet(
                ["finding-a"], [], [], [], CurrentPolicyRevision: null, AtTick: 0, IncompleteLineage: false));

        selected.Should().ContainSingle().Which.Should().Be(primary);
    }
}