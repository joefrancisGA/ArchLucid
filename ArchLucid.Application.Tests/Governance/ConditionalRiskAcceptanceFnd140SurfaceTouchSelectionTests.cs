using ArchLucid.Application.Governance;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Governance;

/// <summary>
/// Mirrors expanded-surface FND-140 fixture: new surface token selects the affected binding.
/// </summary>
[Trait("Suite", "Fnd140")]
[Trait("Category", "Unit")]
public sealed class ConditionalRiskAcceptanceFnd140SurfaceTouchSelectionTests
{
    [Fact]
    public void Select_includes_primary_when_newly_in_scope_surface_touched()
    {
        ConditionalRiskAcceptanceRevalidationSelector.Binding primary = new(
            "primary",
            "affected",
            "affected-control",
            "affected-resource",
            ["primary", "secondary"],
            30,
            "fnd140-p1");

        ConditionalRiskAcceptanceRevalidationSelector.Binding unaffected = new(
            "unaffected",
            "unaffected",
            "unaffected-control",
            "unaffected-resource",
            ["primary", "secondary"],
            30,
            "fnd140-p1");

        // FND-140 incremental path marks the changed finding as touched (surface expansion is on that finding).
        ConditionalRiskAcceptanceRevalidationSelector.ChangeSet changeSet = new(
            ["affected"],
            [],
            [],
            ["newly-in-scope"],
            "fnd140-p1",
            AtTick: 4,
            IncompleteLineage: false);

        IReadOnlyList<string> selected = ConditionalRiskAcceptanceRevalidationSelector.Select(
            [primary, unaffected],
            changeSet);

        selected.Should().ContainSingle().Which.Should().Be("primary");
    }
}