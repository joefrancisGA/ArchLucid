using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Core.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AiDeclaredInfluenceEvidenceReferenceTests
{
    [Fact]
    public void Round_trip_parses_source_label()
    {
        string reference = AiDeclaredInfluenceEvidenceReference.Format("Corporate SharePoint");

        bool parsed = AiDeclaredInfluenceEvidenceReference.TryParse(reference, out string label);

        Assert.True(parsed);
        Assert.Equal("Corporate SharePoint", label);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-influence")]
    [InlineData("ai-influence:v1|missing=")]
    public void TryParse_rejects_invalid_references(string? reference)
    {
        Assert.False(AiDeclaredInfluenceEvidenceReference.TryParse(reference, out _));
    }
}