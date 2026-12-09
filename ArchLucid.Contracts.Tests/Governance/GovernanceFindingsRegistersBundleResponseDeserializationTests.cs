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
            JsonSerializer.Deserialize<GovernanceFindingsRegistersBundleResponse>(json, ContractJson.CamelCaseCompact);

        response.Should().NotBeNull();
        response!.RiskRegister.Should().NotBeNull();
        response.DecisionRegister.Should().NotBeNull();
    }

    [Fact]
    public void Deserialize_nested_null_decision_register_lists_yields_empty_decisions()
    {
        const string json = """
            {
              "riskRegister": {
                "entries": null
              },
              "decisionRegister": {
                "decisions": null
              }
            }
            """;

        GovernanceFindingsRegistersBundleResponse? response =
            JsonSerializer.Deserialize<GovernanceFindingsRegistersBundleResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        response!.RiskRegister.Entries.Should().NotBeNull().And.BeEmpty();
        response.DecisionRegister.Decisions.Should().NotBeNull().And.BeEmpty();
    }
}
