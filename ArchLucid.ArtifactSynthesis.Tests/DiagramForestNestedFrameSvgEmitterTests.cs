using System.Xml.Linq;

using ArchLucid.ArtifactSynthesis.Layout;

namespace ArchLucid.ArtifactSynthesis.Tests;

[Trait("Category", "Unit")]
public sealed class DiagramForestNestedFrameSvgEmitterTests
{
    [Theory]
    [InlineData("subscription", "Research & Development")]
    [InlineData("subnet", "West < East")]
    [InlineData("subnet", "Plain label")]
    public void EmitLayer_round_trips_the_literal_frame_label(string kind, string label)
    {
        XNamespace svg = "http://www.w3.org/2000/svg";
        DiagramForestNestedFrameBounds frame = new(kind, label, "frame-1", 0, 0, 100, 50);
        XElement layer = DiagramForestNestedFrameSvgEmitter.EmitLayer(svg, [frame]);

        XElement roundTripped = XElement.Parse(layer.ToString(SaveOptions.DisableFormatting));

        Assert.Equal(label, roundTripped.Descendants(svg + "title").Single().Value);
        Assert.Equal(label, roundTripped.Descendants(svg + "text").Single().Value);
    }
}
