using System.Xml.Linq;

using ArchLucid.ArtifactSynthesis.Layout;

using FluentAssertions;

namespace ArchLucid.ArtifactSynthesis.Tests;

[Trait("Suite", "ArtifactSynthesis")]
public sealed class DiagramForestResourceGroupFrameSvgEmitterTests
{
    [Theory]
    [InlineData("R&D")]
    [InlineData("Résumé & 東京")]
    [InlineData("𐐨 < work >")]
    public void EmitLayer_round_trips_the_visible_caption_and_accessible_title(string name)
    {
        XNamespace svg = "http://www.w3.org/2000/svg";
        var frame = new DiagramResourceGroupPacker.ResourceGroupFrameBounds(name, "rg-shared", 10, 20, 100, 80);

        XElement roundTripped = XElement.Parse(DiagramForestResourceGroupFrameSvgEmitter.EmitLayer(svg, [frame]).ToString());
        XElement group = roundTripped.Elements().Single();
        Assert.Equal(name, group.Element(svg + "title")!.Value);
        XElement label = group.Elements(svg + "text").Single();
        Assert.Equal(name, label.Value);
        Assert.Empty(label.Elements());
    }

    [Fact]
    public void EmitFrame_labels_empty_resource_group_name_on_canvas()
    {
        XNamespace svg = "http://www.w3.org/2000/svg";
        var frame = new DiagramResourceGroupPacker.ResourceGroupFrameBounds(
            GroupName: string.Empty,
            FrameCellId: "rg-shared",
            X: 10,
            Y: 20,
            Width: 100,
            Height: 80);

        XElement group = DiagramForestResourceGroupFrameSvgEmitter.EmitLayer(svg, [frame]).Elements().Single();

        group.Descendants(svg + "text")
            .Single(element => element.Attribute("class")?.Value == "rg-frame-label")
            .Value
            .Should()
            .Be(DiagramForestResourceGroupFrameSvgEmitter.ResourceGroupNameStoredEmptyCaption);
    }

    [Fact]
    public void EmitFrame_labels_missing_resource_group_name_on_canvas()
    {
        XNamespace svg = "http://www.w3.org/2000/svg";
        var frame = new DiagramResourceGroupPacker.ResourceGroupFrameBounds(
            GroupName: "   ",
            FrameCellId: "rg-shared",
            X: 10,
            Y: 20,
            Width: 100,
            Height: 80);

        XElement group = DiagramForestResourceGroupFrameSvgEmitter.EmitLayer(svg, [frame]).Elements().Single();

        group.Descendants(svg + "text")
            .Single(element => element.Attribute("class")?.Value == "rg-frame-label")
            .Value
            .Should()
            .Be(DiagramForestResourceGroupFrameSvgEmitter.ResourceGroupNameStoredEmptyCaption);
    }

    [Fact]
    public void EmitFrame_labels_null_resource_group_name_on_canvas()
    {
        XNamespace svg = "http://www.w3.org/2000/svg";
        var frame = new DiagramResourceGroupPacker.ResourceGroupFrameBounds(
            GroupName: null!,
            FrameCellId: "rg-shared",
            X: 10,
            Y: 20,
            Width: 100,
            Height: 80);

        XElement group = DiagramForestResourceGroupFrameSvgEmitter.EmitLayer(svg, [frame]).Elements().Single();

        group.Descendants(svg + "text")
            .Single(element => element.Attribute("class")?.Value == "rg-frame-label")
            .Value
            .Should()
            .Be(DiagramForestResourceGroupFrameSvgEmitter.ResourceGroupNameNotStoredCaption);
    }
}
