using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Runs;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Runs;

[Trait("Category", "Unit")]
public sealed class RunAssumptionAcknowledgementDocumentDeserializationTests
{
    [Fact]
    public void Deserialize_null_acknowledged_assumption_ids_yields_empty_list_not_null()
    {
        const string json = """
            {
              "acknowledgedAssumptionIds": null
            }
            """;

        RunAssumptionAcknowledgementDocument? document =
            JsonSerializer.Deserialize<RunAssumptionAcknowledgementDocument>(json, ContractJson.CamelCaseCompact);

        document.Should().NotBeNull();
        document!.AcknowledgedAssumptionIds.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_populated_acknowledgement_preserves_assumption_ids_and_attribution()
    {
        const string json = """
            {
              "evaluationVersion": "assumption-acknowledgement-v1",
              "acknowledgedUtc": "2026-12-01T12:30:00Z",
              "actorUserId": "reviewer-fixture",
              "acknowledgedAssumptionIds": ["ed2fa40c", "b8115f42"]
            }
            """;

        RunAssumptionAcknowledgementDocument document =
            JsonSerializer.Deserialize<RunAssumptionAcknowledgementDocument>(json, ContractJson.CamelCaseCompact)!;

        document.EvaluationVersion.Should().Be(RunAssumptionAcknowledgementDocument.DocumentVersion);
        document.AcknowledgedUtc.Should().Be(new DateTime(2026, 12, 1, 12, 30, 0, DateTimeKind.Utc));
        document.ActorUserId.Should().Be("reviewer-fixture");
        document.AcknowledgedAssumptionIds.Should().Equal("ed2fa40c", "b8115f42");
    }
}
