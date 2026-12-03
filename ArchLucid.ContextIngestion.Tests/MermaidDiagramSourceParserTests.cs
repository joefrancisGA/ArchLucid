using ArchLucid.ContextIngestion.Diagram;
using ArchLucid.Contracts.Architecture;

using FluentAssertions;

namespace ArchLucid.ContextIngestion.Tests;

[Trait("Category", "Unit")]
public sealed class MermaidDiagramSourceParserTests
{
    [Fact]
    public void Parse_C4DeclarationAfterRelationship_UpgradesPlaceholderNode()
    {
        MermaidDiagramSourceParser parser = new();

        DiagramParseResult result = parser.Parse(new DiagramSourceReference
        {
            Name = "architecture.mmd",
            Format = DiagramSourceFormats.Mermaid,
            Content = """
                      C4Context
                      Rel(user, app, "uses")
                      Person(user, "User")
                      System(app, "Application")
                      """,
        });

        result.Model.Nodes.Should().ContainSingle(node =>
            node.Id == "user"
            && node.Label == "User"
            && node.Kind == ArchitectureDiagramNodeKinds.User);
        result.Model.Nodes.Should().ContainSingle(node =>
            node.Id == "app"
            && node.Label == "Application"
            && node.Kind == ArchitectureDiagramNodeKinds.System);

        ArchitectureDiagramEdgeRecord relationship = result.Model.Edges.Should().ContainSingle().Subject;
        relationship.SourceId.Should().Be("user");
        relationship.TargetId.Should().Be("app");
        relationship.Label.Should().Be("uses");
        relationship.Provenance.Should().Be(ArchitectureDiagramProvenanceKinds.Inferred);
    }
}
