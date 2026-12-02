using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Integrations;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Integrations;

[Trait("Category", "Unit")]
public sealed class ItsmFindingCorrelationsDeserializationTests
{
    [Fact]
    public void Deserialize_null_batch_findings_yields_empty_list_not_null()
    {
        const string json = """
            {
              "findings": null
            }
            """;

        ItsmFindingCorrelationsBatchResponse response =
            JsonSerializer.Deserialize<ItsmFindingCorrelationsBatchResponse>(json, ContractJson.CamelCaseCompact)!;

        response.Findings.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_null_correlations_yields_empty_list_not_null()
    {
        const string json = """
            {
              "findingId": "f-1",
              "correlations": null
            }
            """;

        ItsmFindingCorrelationsByFindingResponse response =
            JsonSerializer.Deserialize<ItsmFindingCorrelationsByFindingResponse>(json, ContractJson.CamelCaseCompact)!;

        response.Correlations.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_batch_keeps_each_ticket_link_with_its_finding()
    {
        const string json = """
            {
              "findings": [
                {"findingId": "f-1", "correlations": [
                  {"provider": "Jira", "externalKey": "OPS-32", "externalUrl": "https://tickets.example.test/browse/OPS-32"}
                ]},
                {"findingId": "f-2", "correlations": [
                  {"provider": "ServiceNow", "externalKey": "INC0042", "externalSysId": "id-42"}
                ]}
              ]
            }
            """;

        ItsmFindingCorrelationsBatchResponse response =
            JsonSerializer.Deserialize<ItsmFindingCorrelationsBatchResponse>(json, ContractJson.CamelCaseCompact)!;

        response.Findings.Should().HaveCount(2);
        ItsmFindingCorrelationListItem jira = response.Findings.Should().ContainSingle(f => f.FindingId == "f-1")
            .Which.Correlations.Should().ContainSingle().Which;
        jira.Provider.Should().Be("Jira");
        jira.ExternalKey.Should().Be("OPS-32");
        jira.ExternalUrl.Should().Be("https://tickets.example.test/browse/OPS-32");

        ItsmFindingCorrelationListItem serviceNow = response.Findings.Should().ContainSingle(f => f.FindingId == "f-2")
            .Which.Correlations.Should().ContainSingle().Which;
        serviceNow.Provider.Should().Be("ServiceNow");
        serviceNow.ExternalKey.Should().Be("INC0042");
        serviceNow.ExternalSysId.Should().Be("id-42");
        serviceNow.ExternalUrl.Should().BeNull();
    }
}
