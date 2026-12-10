using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class RecordBulkFindingDispositionDeserializationTests
{
    [Fact]
    public void Deserialize_null_finding_ids_yields_empty_list_not_null()
    {
        const string json = """
            {
              "findingIds": null,
              "disposition": 0,
              "rationale": "bulk update"
            }
            """;

        RecordBulkFindingDispositionRequest? request =
            JsonSerializer.Deserialize<RecordBulkFindingDispositionRequest>(json, ContractJson.CamelCaseCompact);

        request.Should().NotBeNull();
        request!.FindingIds.Should().NotBeNull().And.BeEmpty();
        request.Rationale.Should().Be("bulk update");
    }

    [Fact]
    public void Deserialize_null_updated_finding_ids_yields_empty_list_not_null()
    {
        const string json = """
            {
              "processedCount": 0,
              "updatedFindingIds": null
            }
            """;

        RecordBulkFindingDispositionResponse? response =
            JsonSerializer.Deserialize<RecordBulkFindingDispositionResponse>(json, ContractJson.CamelCaseCompact);

        response.Should().NotBeNull();
        response!.UpdatedFindingIds.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_null_finding_ids_with_default_serializer_yields_empty_list()
    {
        const string json = """
            {
              "findingIds": null,
              "disposition": 0,
              "rationale": "accepted risk"
            }
            """;

        RecordBulkFindingDispositionRequest? request =
            JsonSerializer.Deserialize<RecordBulkFindingDispositionRequest>(json, ContractJson.Default);

        request.Should().NotBeNull();
        request!.FindingIds.Should().NotBeNull().And.BeEmpty();
        request.Rationale.Should().Be("accepted risk");
    }

    [Fact]
    public void Deserialize_populated_bulk_disposition_request_preserves_finding_ids()
    {
        const string json = """
            {
              "findingIds": [ "fnd-a", "fnd-b" ],
              "disposition": 1,
              "rationale": "remediated in wave 1",
              "tradeOffAcknowledgment": "accepted residual"
            }
            """;

        RecordBulkFindingDispositionRequest? request =
            JsonSerializer.Deserialize<RecordBulkFindingDispositionRequest>(json, ContractJson.Default);

        request.Should().NotBeNull();
        request!.FindingIds.Should().Equal("fnd-a", "fnd-b");
        request.TradeOffAcknowledgment.Should().Be("accepted residual");
    }

    [Fact]
    public void Deserialize_null_updated_finding_ids_with_default_serializer_yields_empty_list()
    {
        const string json = """
            {
              "processedCount": 2,
              "updatedFindingIds": null
            }
            """;

        RecordBulkFindingDispositionResponse? response =
            JsonSerializer.Deserialize<RecordBulkFindingDispositionResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        response!.UpdatedFindingIds.Should().NotBeNull().And.BeEmpty();
        response.ProcessedCount.Should().Be(2);
    }
}
