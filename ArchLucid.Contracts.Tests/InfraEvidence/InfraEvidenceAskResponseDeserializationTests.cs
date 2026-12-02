using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class InfraEvidenceAskResponseDeserializationTests
{
    [Fact]
    public void Deserialize_null_citations_yields_empty_list_not_null()
    {
        const string json = """
            {
              "citations": null
            }
            """;

        InfraEvidenceAskResponse? response =
            JsonSerializer.Deserialize<InfraEvidenceAskResponse>(json, ContractJson.CamelCaseCompact);

        response.Should().NotBeNull();
        response!.Citations.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_partial_answer_retains_citations_without_claiming_sufficient_evidence()
    {
        const string json = """
            {
              "topicKind": "ResourceOverview",
              "answer": "Only part of the inventory was collected.",
              "insufficientEvidence": true,
              "citations": [
                { "kind": "CloudResourceId", "id": "11111111-1111-1111-1111-111111111111", "label": "Collected storage account" }
              ]
            }
            """;

        InfraEvidenceAskResponse response =
            JsonSerializer.Deserialize<InfraEvidenceAskResponse>(json, ContractJson.CamelCaseCompact)!;

        response.InsufficientEvidence.Should().BeTrue();
        response.Citations.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            Kind = "CloudResourceId",
            Id = "11111111-1111-1111-1111-111111111111",
            Label = "Collected storage account"
        });
    }
}
