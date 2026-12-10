using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class GovernanceFindingsRegistersBundleResponseDeserializationTests
{
    [Fact]
    public void Deserialize_null_registers_yields_non_null_nested_objects()
    {
        const string json = """
            {
              "riskRegister": null,
              "decisionRegister": null
            }
            """;

        GovernanceFindingsRegistersBundleResponse? response =
            JsonSerializer.Deserialize<GovernanceFindingsRegistersBundleResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        response!.RiskRegister.Should().NotBeNull();
        response.DecisionRegister.Should().NotBeNull();
        response.RiskRegister.Entries.Should().NotBeNull().And.BeEmpty();
        response.DecisionRegister.Decisions.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_nested_null_risk_register_entries_yields_empty_entries()
    {
        const string json = """
            {
              "riskRegister": {
                "entries": null
              },
              "decisionRegister": {
                "decisions": []
              }
            }
            """;

        GovernanceFindingsRegistersBundleResponse? response =
            JsonSerializer.Deserialize<GovernanceFindingsRegistersBundleResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        response!.RiskRegister.Entries.Should().NotBeNull().And.BeEmpty();
        response.DecisionRegister.Decisions.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_registers_yields_non_null_empty_registers()
    {
        const string json = "{}";
 
        GovernanceFindingsRegistersBundleResponse? response =
            JsonSerializer.Deserialize<GovernanceFindingsRegistersBundleResponse>(json, ContractJson.Default);
 
        response.Should().NotBeNull();
        response!.RiskRegister.Should().NotBeNull();
        response.DecisionRegister.Should().NotBeNull();
        response.RiskRegister.Entries.Should().NotBeNull().And.BeEmpty();
        response.DecisionRegister.Decisions.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_round_trips_one_risk_entry_and_one_decision()
    {
        const string json = """
            {
              "riskRegister": {
                "entries": [
                  {
                    "findingId": "f-9",
                    "title": "Public storage",
                    "severity": "High"
                  }
                ]
              },
              "decisionRegister": {
                "decisions": [
                  {
                    "decisionId": "adr-016",
                    "title": "Keep private endpoints",
                    "selectedOption": "Private endpoint",
                    "rationale": "Buyer data stays on the private path."
                  }
                ]
              }
            }
            """;

        GovernanceFindingsRegistersBundleResponse? response =
            JsonSerializer.Deserialize<GovernanceFindingsRegistersBundleResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        response!.RiskRegister.Entries.Should().ContainSingle();
        response.RiskRegister.Entries[0].FindingId.Should().Be("f-9");
        response.RiskRegister.Entries[0].Title.Should().Be("Public storage");
        response.DecisionRegister.Decisions.Should().ContainSingle();
        response.DecisionRegister.Decisions[0].DecisionId.Should().Be("adr-016");

        string roundTrip = JsonSerializer.Serialize(response, ContractJson.Default);

        // Assert on the serialized JSON shape itself to catch wire-contract regressions
        // (e.g., unintended naming policy changes) that a round-trip alone could mask.
        using (JsonDocument doc = JsonDocument.Parse(roundTrip))
        {
            JsonElement root = doc.RootElement;

            root.ValueKind.Should().Be(JsonValueKind.Object);

            root.TryGetProperty("riskRegister", out JsonElement riskRegister).Should().BeTrue();
            riskRegister.TryGetProperty("entries", out _).Should().BeTrue();

            root.TryGetProperty("decisionRegister", out JsonElement decisionRegister).Should().BeTrue();
            decisionRegister.TryGetProperty("decisions", out _).Should().BeTrue();
        }

        GovernanceFindingsRegistersBundleResponse? restored =
            JsonSerializer.Deserialize<GovernanceFindingsRegistersBundleResponse>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        restored!.RiskRegister.Entries.Should().ContainSingle();
        restored.RiskRegister.Entries[0].Severity.Should().Be("High");
        restored.DecisionRegister.Decisions.Should().ContainSingle();
        restored.DecisionRegister.Decisions[0].SelectedOption.Should().Be("Private endpoint");
    }
}