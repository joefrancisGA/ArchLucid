using System.Text.Json;

using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Architecture;

[Trait("Category", "Unit")]
public sealed class InfrastructureDiagramComparisonCreateRequestDeserializationTests
{
    [Fact]
    public void Deserialize_null_sources_yields_empty_list_not_null()
    {
        Guid snapshotId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        string json = $$"""
            {
              "snapshotId": "{{snapshotId}}",
              "sources": null
            }
            """;

        InfrastructureDiagramComparisonCreateRequest? request =
            JsonSerializer.Deserialize<InfrastructureDiagramComparisonCreateRequest>(json, ContractJson.CamelCaseCompact);

        request.Should().NotBeNull();
        request!.Sources.Should().NotBeNull();
        request.Sources.Should().BeEmpty();
    }

    [Fact]
    public void Deserialize_populated_comparison_preserves_each_diagram_input()
    {
        const string json = """
            {
              "snapshotId": "11111111-1111-1111-1111-111111111111",
              "sources": [
                {"name": "Current", "format": "mermaid", "content": "flowchart LR; App-->DB"},
                {"name": "Proposed", "format": "mermaid", "content": "flowchart LR; App-->Queue"}
              ]
            }
            """;

        InfrastructureDiagramComparisonCreateRequest request =
            JsonSerializer.Deserialize<InfrastructureDiagramComparisonCreateRequest>(json, ContractJson.CamelCaseCompact)!;

        request.SnapshotId.Should().Be(Guid.Parse("11111111-1111-1111-1111-111111111111"));
        request.Sources.Should().BeEquivalentTo(new[]
        {
            new DiagramSourceReference { Name = "Current", Format = "mermaid", Content = "flowchart LR; App-->DB" },
            new DiagramSourceReference { Name = "Proposed", Format = "mermaid", Content = "flowchart LR; App-->Queue" }
        });
    }
}
