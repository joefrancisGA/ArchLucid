using ArchLucid.Application.Diagrams;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using FluentAssertions;
using Xunit;

namespace ArchLucid.Application.Tests.InfraEvidence.SecureNowArchitect;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class SecurityEvidencePathHopRelationshipLabelTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Format_returns_relationship_type_not_stored_when_edge_type_missing(string? edgeType)
    {
        SecurityEvidencePathHopRelationshipLabel.Format(edgeType)
            .Should()
            .Be(ManifestDiagramHonestyCopy.RelationshipTypeNotStored);
    }

    [Fact]
    public void Format_returns_not_recognized_for_unknown_edge_types_instead_of_raw_tokens()
    {
        SecurityEvidencePathHopRelationshipLabel.Format("FutureRelationship")
            .Should()
            .Be("Relationship type FutureRelationship was not recognized.");
    }
}