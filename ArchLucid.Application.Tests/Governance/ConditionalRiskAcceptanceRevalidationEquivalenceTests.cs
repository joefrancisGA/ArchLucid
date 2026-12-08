using ArchLucid.Application.Governance;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ConditionalRiskAcceptanceRevalidationEquivalenceTests
{
    [Fact]
    public void Empty_touches_without_policy_revision_are_non_material()
    {
        ConditionalRiskAcceptanceRevalidationSelector.ChangeSet changes = new(
            TouchedFindings: [],
            TouchedControls: [],
            TouchedResources: [],
            TouchedSurfaceTokens: [],
            CurrentPolicyRevision: null,
            AtTick: 1,
            IncompleteLineage: false);

        ConditionalRiskAcceptanceRevalidationEquivalence.IsNonMaterialChange(changes).Should().BeTrue();
    }

    [Fact]
    public void Policy_revision_drifts_are_material()
    {
        ConditionalRiskAcceptanceRevalidationSelector.ChangeSet changes = new(
            TouchedFindings: [],
            TouchedControls: [],
            TouchedResources: [],
            TouchedSurfaceTokens: [],
            CurrentPolicyRevision: "sha",
            AtTick: 1,
            IncompleteLineage: false);

        ConditionalRiskAcceptanceRevalidationEquivalence.IsNonMaterialChange(changes).Should().BeFalse();
    }
}