using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Ingestion;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Ingestion;

[Trait("Category", "Unit")]
public sealed class FastPathContextPreviewResponseDeserializationTests
{
    [Fact]
    public void Deserialize_null_elements_yields_empty_list_not_null()
    {
        const string json = """
            {
              "elements": null
            }
            """;

        FastPathContextPreviewResponse? response =
            JsonSerializer.Deserialize<FastPathContextPreviewResponse>(json, ContractJson.CamelCaseCompact);

        response.Should().NotBeNull();
        response!.Elements.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_preview_without_a_mode_retains_heuristic_label_and_reason()
    {
        const string json = """
            {
              "sourceUrl": "https://example.test/shop",
              "elements": [{
                "elementId": "storefront",
                "name": "Storefront",
                "kind": "SoftwareSystem",
                "reasoningTrace": "Inferred from repository name"
              }]
            }
            """;

        FastPathContextPreviewResponse response =
            JsonSerializer.Deserialize<FastPathContextPreviewResponse>(json, ContractJson.CamelCaseCompact)!;

        response.SourceUrl.Should().Be("https://example.test/shop");
        response.Mode.Should().Be("heuristic-v1");
        FastPathContextElementDto element = response.Elements.Should().ContainSingle().Which;
        element.ElementId.Should().Be("storefront");
        element.Name.Should().Be("Storefront");
        element.Kind.Should().Be("SoftwareSystem");
        element.ReasoningTrace.Should().Be("Inferred from repository name");
    }
}
