using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class InfraEvidenceAskResponseDeserializationTests
{
    private const string PartialAnswerJson = """
        {
          "topicKind": "ResourceOverview",
          "answer": "Only part of the inventory was collected.",
          "insufficientEvidence": true,
          "citations": [
            { "kind": "CloudResourceId", "id": "11111111-1111-1111-1111-111111111111", "label": "Collected storage account" }
          ]
        }
        """;

    [Fact]
    public void Deserialize_null_citations_yields_empty_list_not_null()
    {
        const string json = """
            {
              "citations": null
            }
            """;

        InfraEvidenceAskResponse? response =
            JsonSerializer.Deserialize<InfraEvidenceAskResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        response!.Citations.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_payload_keeps_empty_ask_defaults()
    {
        const string json = "{}";

        InfraEvidenceAskResponse? response =
            JsonSerializer.Deserialize<InfraEvidenceAskResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        // Omitted properties never call setters, so field initializers remain.
        response!.TopicKind.Should().BeEmpty();
        response.Answer.Should().BeEmpty();
        response.InsufficientEvidence.Should().BeFalse();
        response.Citations.Should().NotBeNull().And.BeEmpty();
        response.SimulatorLabel.Should().BeNull();
        response.ViewPlan.Should().BeNull();
    }

    [Fact]
    public void Deserialize_partial_answer_retains_citations_without_claiming_sufficient_evidence()
    {
        InfraEvidenceAskResponse? response =
            JsonSerializer.Deserialize<InfraEvidenceAskResponse>(PartialAnswerJson, ContractJson.Default);

        response.Should().NotBeNull();
        AssertPartialAnswer(response!);
    }

    [Fact]
    public void Deserialize_round_trips_partial_answer()
    {
        InfraEvidenceAskResponse? response =
            JsonSerializer.Deserialize<InfraEvidenceAskResponse>(PartialAnswerJson, ContractJson.Default);

        response.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(response, ContractJson.Default);
        InfraEvidenceAskResponse? restored =
            JsonSerializer.Deserialize<InfraEvidenceAskResponse>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        AssertPartialAnswer(restored!);
    }

    private static void AssertPartialAnswer(InfraEvidenceAskResponse response)
    {
        response.TopicKind.Should().Be("ResourceOverview");
        response.Answer.Should().Be("Only part of the inventory was collected.");
        response.InsufficientEvidence.Should().BeTrue();
        response.Citations.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            Kind = "CloudResourceId",
            Id = "11111111-1111-1111-1111-111111111111",
            Label = "Collected storage account",
        });
        // Omitted simulator label and view plan stay null, and Default omits them on the way back out.
        response.SimulatorLabel.Should().BeNull();
        response.ViewPlan.Should().BeNull();
    }
}
