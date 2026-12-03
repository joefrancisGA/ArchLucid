using ArchLucid.ArtifactSynthesis.Layout;

using FluentAssertions;

namespace ArchLucid.ArtifactSynthesis.Tests;

[Trait("Category", "Unit")]
public sealed class DiagramInventoryNodeCanvasLabelFormatterTests
{
    private static readonly DiagramForestLayoutOptions DefaultOptions = new();

    [Fact]
    public void FormatLines_uses_omission_sentence_when_resource_name_missing()
    {
        IReadOnlyList<string> lines = DiagramInventoryNodeCanvasLabelFormatter.FormatLines(
            "   ",
            [],
            DefaultOptions);

        lines.Should().Equal("Resource name was stored empty.");
    }

    [Fact]
    public void FormatLines_keeps_short_names_on_one_line()
    {
        IReadOnlyList<string> lines = DiagramInventoryNodeCanvasLabelFormatter.FormatLines(
            "vnet-eastus",
            ["vnet-eastus", "vnet-westus"],
            DefaultOptions);

        lines.Should().Equal("vnet-eastus");
    }

    [Fact]
    public void FormatLines_truncates_auto_generated_names_with_unique_prefix()
    {
        string longName = $"vm-production-eastus-{new string('a', 30)}-001";
        string peerName = $"vm-production-eastus-{new string('a', 30)}-002";
        IReadOnlyList<string> peerNames = [longName, peerName];

        IReadOnlyList<string> lines = DiagramInventoryNodeCanvasLabelFormatter.FormatLines(
            longName,
            peerNames,
            new DiagramForestLayoutOptions { UniformNodeWidth = 400 });

        lines.Should().HaveCount(2);
        lines[0].Should().EndWith("...");
        lines[0].Should().Contain("vm-production-eastus");
        lines[1].Should().Be(DiagramInventoryNodeCanvasLabelFormatter.NameShortenedOnCanvasHonesty);
    }

    [Fact]
    public void FormatLines_keeps_the_distinguishing_prefix_when_a_less_similar_peer_exists()
    {
        const string common = "vm-production-eastus-customer-";
        const string first = common + "10001";
        const string second = common + "20001";
        string[] peers = [first, "storage-westus-003", second];

        IReadOnlyList<string> firstLines = DiagramInventoryNodeCanvasLabelFormatter.FormatLines(
            first, peers, DefaultOptions, textColumnMaxWidthPx: 120);
        IReadOnlyList<string> secondLines = DiagramInventoryNodeCanvasLabelFormatter.FormatLines(
            second, peers, DefaultOptions, textColumnMaxWidthPx: 120);

        firstLines[0].Should().StartWith(common + "1");
        secondLines[0].Should().StartWith(common + "2");
        firstLines[0].Should().NotBe(secondLines[0]);
    }

    [Fact]
    public void FormatLines_wraps_non_auto_generated_names_when_needed()
    {
        IReadOnlyList<string> lines = DiagramInventoryNodeCanvasLabelFormatter.FormatLines(
            "Azure Kubernetes Service (AKS) Cluster",
            ["Azure Kubernetes Service (AKS) Cluster"],
            new DiagramForestLayoutOptions { UniformNodeWidth = 160, NodePaddingX = 8 });

        lines.Count.Should().BeGreaterThan(1);
        string.Join(' ', lines).Should().Be("Azure Kubernetes Service (AKS) Cluster");
    }
}
