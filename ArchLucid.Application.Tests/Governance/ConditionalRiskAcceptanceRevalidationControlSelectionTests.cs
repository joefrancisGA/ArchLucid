using ArchLucid.Application.Governance;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ConditionalRiskAcceptanceRevalidationControlSelectionTests
{
    private static readonly ProjectScopeKey Scope =
        ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    [Fact]
    public async Task Control_touch_narrows_index_selection_to_matching_binding()
    {
        Guid primary = Guid.NewGuid();
        InMemoryConditionalRiskAcceptanceRevalidationIndexStore store = new();

        await store.ReplaceProjectScopeAsync(
            Scope,
            [
                new(primary, "finding-a", "control-a", Guid.NewGuid(), ["edge-a"], DateTimeOffset.UtcNow.AddDays(3), "p1"),
            ]);

        ConditionalRiskAcceptanceRevalidationCoordinator coordinator = new(
            store,
            new PassThroughConditionalRiskAcceptanceRevalidationChangeExpander());

        IReadOnlyList<Guid> selected = await coordinator.SelectRiskExceptionIdsAsync(
            Scope,
            ConditionalRiskAcceptanceRevalidationControlChangeAdapter.FromControlTouches(
                ["control-a"],
                atTickUtc: 0,
                currentPolicyRevision: null),
            CancellationToken.None);

        selected.Should().ContainSingle().Which.Should().Be(primary);
    }
}