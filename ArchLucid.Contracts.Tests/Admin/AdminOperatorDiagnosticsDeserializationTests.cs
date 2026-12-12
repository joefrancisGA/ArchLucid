using System.Text.Json;

using ArchLucid.Contracts.Admin;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Admin;

[Trait("Category", "Unit")]
public sealed class AdminOperatorDiagnosticsDeserializationTests
{
    private static readonly Guid FirstOutboxId = Guid.Parse("00000000-0000-4000-8000-000000000001");

    private static readonly Guid SecondOutboxId = Guid.Parse("00000000-0000-4000-8000-000000000002");

    private const string PopulatedBulkRetryJson = """
        {
          "retriedCount": 2,
          "retriedOutboxIds": [
            "00000000-0000-4000-8000-000000000001",
            "00000000-0000-4000-8000-000000000002"
          ]
        }
        """;

    private const string PopulatedQualityGateJson = """
        {
          "enabled": true,
          "mode": "PilotStrict",
          "semanticWarnBelow": 0.7,
          "semanticRejectBelow": 0.5,
          "enforceOnReject": true,
          "perAgentTypeFloors": [{
            "agentType": "Topology",
            "hasPerAgentOverride": true,
            "semanticWarnBelow": 0.9,
            "semanticRejectBelow": 0.75
          }]
        }
        """;

    [Fact]
    public void Deserialize_null_per_agent_type_floors_yields_empty_list_not_null()
    {
        const string json = """
            {
              "perAgentTypeFloors": null
            }
            """;

        AdminQualityGateDiagnosticsResponse? result =
            JsonSerializer.Deserialize<AdminQualityGateDiagnosticsResponse>(json, ContractJson.Default);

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
            JsonSerializer.Deserialize<IntegrationOutboxDeadLetterBulkRetryResponse>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.RetriedOutboxIds.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_operator_diagnostics_keep_empty_defaults()
    {
        const string json = "{}";

        AdminQualityGateDiagnosticsResponse? qualityGate =
            JsonSerializer.Deserialize<AdminQualityGateDiagnosticsResponse>(json, ContractJson.Default);
        IntegrationOutboxDeadLetterBulkRetryResponse? bulkRetry =
            JsonSerializer.Deserialize<IntegrationOutboxDeadLetterBulkRetryResponse>(json, ContractJson.Default);

        qualityGate.Should().NotBeNull();
        bulkRetry.Should().NotBeNull();
        // Omitted properties never call init setters, so the field initializers stay in place.
        qualityGate!.Enabled.Should().BeFalse();
        qualityGate.Mode.Should().BeEmpty();
        qualityGate.StructuralWarnBelow.Should().Be(0);
        qualityGate.StructuralRejectBelow.Should().Be(0);
        qualityGate.SemanticWarnBelow.Should().Be(0);
        qualityGate.SemanticRejectBelow.Should().Be(0);
        qualityGate.PilotStrictMinStructuralCompleteness.Should().Be(0);
        qualityGate.PilotStrictMinSemanticScore.Should().Be(0);
        qualityGate.PilotStrictMinEvidenceRefCount.Should().Be(0);
        qualityGate.PilotStrictMinFaithfulnessSupportRatio.Should().BeNull();
        qualityGate.PilotStrictMinAgentResultFaithfulnessSupportRatio.Should().BeNull();
        qualityGate.EnforceOnReject.Should().BeFalse();
        qualityGate.BlockRunOnReject.Should().BeFalse();
        qualityGate.PerAgentTypeFloors.Should().NotBeNull().And.BeEmpty();
        bulkRetry!.RetriedCount.Should().Be(0);
        bulkRetry.RetriedOutboxIds.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_bulk_retry_retains_count_and_outbox_ids()
    {
        IntegrationOutboxDeadLetterBulkRetryResponse? result =
            JsonSerializer.Deserialize<IntegrationOutboxDeadLetterBulkRetryResponse>(
                PopulatedBulkRetryJson,
                ContractJson.Default);

        result.Should().NotBeNull();
        AssertPopulatedBulkRetry(result!);
    }

    [Fact]
    public void Deserialize_quality_gate_floors_retain_the_agent_override()
    {
        AdminQualityGateDiagnosticsResponse? result =
            JsonSerializer.Deserialize<AdminQualityGateDiagnosticsResponse>(
                PopulatedQualityGateJson,
                ContractJson.Default);

        result.Should().NotBeNull();
        AssertPopulatedQualityGate(result!);
    }

    [Fact]
    public void Deserialize_round_trips_populated_operator_diagnostics()
    {
        AdminQualityGateDiagnosticsResponse? qualityGate =
            JsonSerializer.Deserialize<AdminQualityGateDiagnosticsResponse>(
                PopulatedQualityGateJson,
                ContractJson.Default);
        IntegrationOutboxDeadLetterBulkRetryResponse? bulkRetry =
            JsonSerializer.Deserialize<IntegrationOutboxDeadLetterBulkRetryResponse>(
                PopulatedBulkRetryJson,
                ContractJson.Default);

        qualityGate.Should().NotBeNull();
        bulkRetry.Should().NotBeNull();

        AdminQualityGateDiagnosticsResponse? restoredQualityGate =
            JsonSerializer.Deserialize<AdminQualityGateDiagnosticsResponse>(
                JsonSerializer.Serialize(qualityGate, ContractJson.Default),
                ContractJson.Default);
        IntegrationOutboxDeadLetterBulkRetryResponse? restoredBulkRetry =
            JsonSerializer.Deserialize<IntegrationOutboxDeadLetterBulkRetryResponse>(
                JsonSerializer.Serialize(bulkRetry, ContractJson.Default),
                ContractJson.Default);

        restoredQualityGate.Should().NotBeNull();
        restoredBulkRetry.Should().NotBeNull();
        AssertPopulatedQualityGate(restoredQualityGate!);
        AssertPopulatedBulkRetry(restoredBulkRetry!);
    }

    private static void AssertPopulatedBulkRetry(IntegrationOutboxDeadLetterBulkRetryResponse result)
    {
        result.RetriedCount.Should().Be(2);
        result.RetriedOutboxIds.Should().BeEquivalentTo(new[]
        {
            FirstOutboxId,
            SecondOutboxId,
        });
    }

    private static void AssertPopulatedQualityGate(AdminQualityGateDiagnosticsResponse result)
    {
        result.Enabled.Should().BeTrue();
        result.Mode.Should().Be("PilotStrict");
        result.SemanticWarnBelow.Should().Be(0.7);
        result.SemanticRejectBelow.Should().Be(0.5);
        result.EnforceOnReject.Should().BeTrue();
        AdminQualityGateAgentFloorDiagnostics topology = result.PerAgentTypeFloors.Should().ContainSingle().Subject;
        topology.AgentType.Should().Be("Topology");
        topology.HasPerAgentOverride.Should().BeTrue();
        topology.SemanticWarnBelow.Should().Be(0.9);
        topology.SemanticRejectBelow.Should().Be(0.75);
    }
}
