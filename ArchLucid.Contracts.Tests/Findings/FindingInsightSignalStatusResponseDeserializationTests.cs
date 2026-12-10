using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Findings;

[Trait("Category", "Unit")]
public sealed class FindingInsightSignalStatusResponseDeserializationTests
{
    private const string PopulatedJson = """
        {
          "kinds": [
            "DidNotThinkOfThat",
            "Expected",
            "DismissAsChecklist"
          ]
        }
        """;

    [Fact]
    public void Deserialize_null_kinds_yields_empty_list_not_null()
    {
        const string json = """
            {
              "kinds": null
            }
            """;

        FindingInsightSignalStatusResponse? response =
            JsonSerializer.Deserialize<FindingInsightSignalStatusResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        response!.Kinds.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_payload_keeps_empty_kinds()
    {
        const string json = "{}";

        FindingInsightSignalStatusResponse? response =
            JsonSerializer.Deserialize<FindingInsightSignalStatusResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        // Omitted kinds never calls the init setter, so the empty initializer remains.
        response!.Kinds.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_preserves_named_kind_order()
    {
        FindingInsightSignalStatusResponse? response =
            JsonSerializer.Deserialize<FindingInsightSignalStatusResponse>(PopulatedJson, ContractJson.Default);

        response.Should().NotBeNull();
        // DefinedEnumJsonConverter reads names. DidNotThinkOfThat is ordinal zero and is still a real value when present.
        response!.Kinds.Should().Equal(
            FindingInsightSignalKind.DidNotThinkOfThat,
            FindingInsightSignalKind.Expected,
            FindingInsightSignalKind.DismissAsChecklist);
    }

    [Fact]
    public void Deserialize_round_trips_named_kinds()
    {
        FindingInsightSignalStatusResponse? response =
            JsonSerializer.Deserialize<FindingInsightSignalStatusResponse>(PopulatedJson, ContractJson.Default);

        response.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(response, ContractJson.Default);
        FindingInsightSignalStatusResponse? restored =
            JsonSerializer.Deserialize<FindingInsightSignalStatusResponse>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        restored!.Kinds.Should().Equal(response!.Kinds);
    }
}
