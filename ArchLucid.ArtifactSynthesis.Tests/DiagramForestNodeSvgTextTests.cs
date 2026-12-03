using System.Xml.Linq;

using ArchLucid.ArtifactSynthesis.Layout;

namespace ArchLucid.ArtifactSynthesis.Tests;

[Trait("Category", "Unit")]
public sealed class DiagramForestNodeSvgTextTests
{
    [Fact]
    public void Emits_label_and_accessibility_title_as_literal_text()
    {
        XNamespace ns = "http://www.w3.org/2000/svg";
        const string label = """R&D <shared> "production" """;
        DiagramForestNodeMetrics metrics = new(
            230, 48, [label],
            null, [], null, null, [],
            new DiagramNodeHumanCaption(label, null, null, label, label),
            DiagramInventoryPictogramKind.Compute, null, false, [], false);

        XElement svg = DiagramForestNodeSvgEmitter.Emit(ns, "example", 230, 48, metrics, new());
        string text = svg.ToString(SaveOptions.DisableFormatting);
        XElement parsed = XElement.Parse(text);

        Assert.Equal(label, (string?)parsed.Element(ns + "title"));
        Assert.Contains(parsed.Descendants(ns + "tspan"), t => t.Value == label);
        Assert.Contains("R&amp;D &lt;shared&gt;", text, StringComparison.Ordinal);
        Assert.DoesNotContain("&amp;amp;", text, StringComparison.Ordinal);
    }
}
