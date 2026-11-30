using ArchLucid.ArtifactSynthesis.Layout;
using ArchLucid.ArtifactSynthesis.Models;

namespace ArchLucid.ArtifactSynthesis.Tests;

[Trait("Category", "Unit")]
public sealed class DiagramForestDataFlowGutterCollisionTests
{
    [Theory]
    [InlineData(575, false)]
    [InlineData(690, true)]
    public void TryRoute_rejects_a_card_between_gutter_samples_and_preserves_clear_routes(
        int cardX,
        bool expectClear)
    {
        DiagramNode source = new() { NodeId = "source", Label = "Source" };
        DiagramNode target = new() { NodeId = "target", Label = "Target" };
        DiagramNode other = new() { NodeId = "other", Label = "Another resource" };
        DiagramForestDataFlowColumnLayout.NodePlacement from = new(source, 0, 100, 200, 40, null!, 0);
        DiagramForestDataFlowColumnLayout.NodePlacement to = new(target, 1000, 600, 200, 40, null!, 1);
        DiagramForestDataFlowColumnLayout.ColumnInfo[] columns =
        [
            new(0, "Source", 0, 200, 0),
            new(1, "Target", 1000, 200, 1),
        ];
        DiagramResourceGroupPacker.NodePlacementBounds[] bounds =
        [
            new(source, 0, 100, 200, 40),
            new(target, 1000, 600, 200, 40),
            // This card can straddle the X=600 gutter between sample heights.
            new(other, cardX, 138, 60, 14),
        ];

        DiagramForestOrthogonalEdgeRouter.RouteResult? route = DiagramForestDataFlowEdgeRouter.TryRoute(
            from, to, columns, bounds, source.NodeId, target.NodeId, new DiagramForestLayoutOptions());

        if (!expectClear)
        {
            Assert.Null(route);
            return;
        }

        Assert.NotNull(route);
        Assert.Equal(200, route.Segments[0].X1);
        Assert.Equal(1000, route.Segments[^1].X2);
    }
}
