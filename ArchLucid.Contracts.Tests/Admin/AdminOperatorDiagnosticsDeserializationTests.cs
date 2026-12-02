using System.Text.Json;

using ArchLucid.Contracts.Admin;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Admin;

[Trait("Category", "Unit")]
public sealed class AdminOperatorDiagnosticsDeserializationTests
{
    [Fact]
    public void Deserialize_null_per_agent_type_floors_yields_empty_list_not_null()
    {
        const string json = """
            {
              "perAgentTypeFloors": null
            }
            """;

        AdminQualityGateDiagnosticsResponse? result =
            JsonSerializer.Deserialize<AdminQualityGateDiagnosticsResponse>(json, ContractJson.CamelCaseCompact);

        result.Should().NotBeNull();
        result!.PerAgentTypeFloors.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_null_retried_outbox_ids_yields_empty_list_not_null()
    {
        const string json = """
            {
              "retriedOutboxIds": null
            }
            """;

        IntegrationOutboxDeadLetterBulkRetryResponse? result =
            JsonSerializer.Deserialize<IntegrationOutboxDeadLetterBulkRetryResponse>(json, ContractJson.CamelCaseCompact);

        result.Should().NotBeNull();
        result!.RetriedOutboxIds.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_bulk_retry_retains_count_and_outbox_ids()
    {
        const string json = """
            {
              "retriedCount": 2,
              "retriedOutboxIds": [
                "00000000-0000-4000-8000-000000000001",
                "00000000-0000-4000-8000-000000000002"
              ]
            }
            """;

        IntegrationOutboxDeadLetterBulkRetryResponse result =
            JsonSerializer.Deserialize<IntegrationOutboxDeadLetterBulkRetryResponse>(json, ContractJson.CamelCaseCompact)!;

        result.RetriedCount.Should().Be(2);
        result.RetriedOutboxIds.Should().BeEquivalentTo(new[]
        {
            Guid.Parse("00000000-0000-4000-8000-000000000001"),
            Guid.Parse("00000000-0000-4000-8000-000000000002")
        });
    }

    [Fact]
    public void Deserialize_quality_gate_floors_retain_the_agent_override()
    {
        const string json = """
            {
              "enabled": true,
              "semanticWarnBelow": 0.7,
              "semanticRejectBelow": 0.5,
              "perAgentTypeFloors": [{
                "agentType": "Topology",
                "hasPerAgentOverride": true,
                "semanticWarnBelow": 0.9,
                "semanticRejectBelow": 0.75
              }]
            }
            """;

        AdminQualityGateDiagnosticsResponse result =
            JsonSerializer.Deserialize<AdminQualityGateDiagnosticsResponse>(json, ContractJson.CamelCaseCompact)!;

        result.Enabled.Should().BeTrue();
        result.SemanticWarnBelow.Should().Be(0.7);
        result.SemanticRejectBelow.Should().Be(0.5);
        AdminQualityGateAgentFloorDiagnostics topology = result.PerAgentTypeFloors.Should().ContainSingle().Which;
        topology.AgentType.Should().Be("Topology");
        topology.HasPerAgentOverride.Should().BeTrue();
        topology.SemanticWarnBelow.Should().Be(0.9);
        topology.SemanticRejectBelow.Should().Be(0.75);
    }
}
