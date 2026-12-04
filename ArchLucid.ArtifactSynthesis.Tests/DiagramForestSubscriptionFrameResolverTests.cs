using ArchLucid.ArtifactSynthesis.Layout;
using ArchLucid.ArtifactSynthesis.Models;

using FluentAssertions;

namespace ArchLucid.ArtifactSynthesis.Tests;

[Trait("Category", "Unit")]
public sealed class DiagramForestSubscriptionFrameResolverTests
{
    public static TheoryData<DiagramMode, bool> SubscriptionScopeExpectations { get; } = new()
    {
        { DiagramMode.Executive, true },
        { DiagramMode.Architecture, true },
        { DiagramMode.Network, true },
        { DiagramMode.Security, true },
        { DiagramMode.Identity, true },
        { DiagramMode.Data, true },
        { DiagramMode.DataFlow, true },
        { DiagramMode.DataArchitecture, true },
        { DiagramMode.FullSubscription, true },
        { DiagramMode.ResourceGroup, false },
        { DiagramMode.SelectedResources, false },
        { DiagramMode.DependencyNeighborhood, false },
    };

    [Theory]
    [MemberData(nameof(SubscriptionScopeExpectations))]
    public void ShouldDraw_matches_subscription_scoped_modes(DiagramMode mode, bool expected)
    {
        string title = $"Azure inventory ({mode})";

        DiagramForestSubscriptionFrameResolver.ShouldDraw(title).Should().Be(expected);
    }

    [Fact]
    public void Resolve_returns_bounds_for_subscription_scoped_title()
    {
        DiagramForestNestedFrameBounds? bounds = DiagramForestSubscriptionFrameResolver.Resolve(
            "Azure inventory (FullSubscription)",
            [
                new DiagramResourceGroupPacker.NodePlacementBounds(
                    new DiagramNode { NodeId = "a", Label = "a" },
                    10,
                    20,
                    100,
                    80,
                    "cell",
                    null,
                    false),
                new DiagramResourceGroupPacker.NodePlacementBounds(
                    new DiagramNode { NodeId = "b", Label = "b" },
                    200,
                    140,
                    70,
                    90,
                    "second-cell",
                    null,
                    false),
            ]);

        bounds.Should().NotBeNull();
        bounds!.FrameId.Should().Be("sub-frame");
        bounds.Label.Should().Be("Subscription name was not stored.");
        bounds.X.Should().BeLessThan(10, "the frame leaves padding before the leftmost card");
        bounds.Y.Should().BeLessThan(20, "the frame leaves padding above the highest card");
        (bounds.X + bounds.Width).Should().BeGreaterThanOrEqualTo(270, "the frame contains the full rightmost card");
        (bounds.Y + bounds.Height).Should().BeGreaterThanOrEqualTo(230, "the frame contains the full lowest card");
    }

    [Fact]
    public void Resolve_labels_whitespace_subscription_suffix_as_stored_empty()
    {
        DiagramForestNestedFrameBounds? bounds = DiagramForestSubscriptionFrameResolver.Resolve(
            "Azure inventory (FullSubscription) —    ",
            [
                new DiagramResourceGroupPacker.NodePlacementBounds(
                    new DiagramNode { NodeId = "a", Label = "a" },
                    10,
                    20,
                    100,
                    80,
                    "cell",
                    null,
                    false),
            ]);

        bounds.Should().NotBeNull();
        bounds!.Label.Should().Be("Subscription name was stored empty.");
    }

    [Fact]
    public void ShouldDraw_throws_when_title_is_null()
    {
        Action act = () => DiagramForestSubscriptionFrameResolver.ShouldDraw(null!);

        act.Should().Throw<ArgumentNullException>();
    }
}
