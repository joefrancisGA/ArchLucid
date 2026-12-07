using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Contracts.ArchitectureIntelligence;

namespace ArchLucid.Application.Tests.ArchitectureIntelligence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ArchitectureKnowledgeModelClonerTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Clone_preserves_each_dictionary_key_comparer_and_isolates_edits(bool ignoreCase)
    {
        StringComparer comparer = ignoreCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
        ArchitectureKnowledgeModel source = new()
        {
            FramingAnswers = new(comparer) { ["RTO"] = "30 min" },
            Elements = [new() { Properties = new(comparer) { ["Owner"] = "Operations" } }],
        };

        ArchitectureKnowledgeModel clone = ArchitectureKnowledgeModelCloner.Clone(source);

        Assert.Equal(ignoreCase, clone.FramingAnswers.ContainsKey("rto"));
        Assert.Equal(ignoreCase, clone.Elements[0].Properties.ContainsKey("owner"));
        clone.FramingAnswers["RTO"] = "45 min";
        clone.Elements[0].Properties["Owner"] = "Platform";
        Assert.Equal("30 min", source.FramingAnswers["RTO"]);
        Assert.Equal("Operations", source.Elements[0].Properties["Owner"]);
    }

    [Fact]
    public void Clone_preserves_nested_passage_provenance_without_sharing_the_locator()
    {
        SourcePassageLocator locator = new()
        {
            ArtifactId = "design-notes",
            Quote = "Billing owns reconciliation",
            StartOffset = 12,
            EndOffset = 38,
            SectionPath = "Operations / Ownership",
        };
        ArchitectureKnowledgeModel source = new()
        {
            Elements = [new() { Provenance = new ClaimProvenance { PassageLocator = locator } }],
        };

        ArchitectureKnowledgeModel clone = ArchitectureKnowledgeModelCloner.Clone(source);
        ClaimProvenance? provenance = clone.Elements[0].Provenance;
        Assert.NotNull(provenance);
        SourcePassageLocator? copied = provenance.PassageLocator;

        Assert.NotNull(copied);
        Assert.NotSame(locator, copied);
        Assert.Equal("design-notes", copied.ArtifactId);
        Assert.Equal(12, copied.StartOffset);
        Assert.Equal(38, copied.EndOffset);
        Assert.Equal("Operations / Ownership", copied.SectionPath);
        Assert.Equal("Billing owns reconciliation", copied.Quote);
        copied.Quote = "Updated ownership";
        Assert.Equal("Billing owns reconciliation", locator.Quote);
    }
}
