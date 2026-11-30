using ArchLucid.ContextIngestion.Canonicalization;
using ArchLucid.ContextIngestion.Models;

namespace ArchLucid.ContextIngestion.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class CanonicalDeduplicatorFieldBoundaryTests
{
    [Fact]
    public void Distinct_label_and_text_fields_do_not_collapse_when_they_contain_separators()
    {
        CanonicalObject first = Requirement("routing | edge", "handle retries", "brief");
        CanonicalObject second = Requirement("routing ", " edge|handle retries", "brief");
        CanonicalObject recoveredDuplicate = Requirement("ROUTING | EDGE", "HANDLE RETRIES", "BRIEF");

        IReadOnlyList<CanonicalObject> result = new CanonicalDeduplicator().Deduplicate(
            [first, second, recoveredDuplicate]);

        Assert.Collection(result, item => Assert.Same(first, item), item => Assert.Same(second, item));
    }

    private static CanonicalObject Requirement(string name, string text, string sourceId) =>
        new()
        {
            ObjectType = "Requirement",
            Name = name,
            SourceType = "Document",
            SourceId = sourceId,
            Properties = new Dictionary<string, string> { ["text"] = text },
        };
}
