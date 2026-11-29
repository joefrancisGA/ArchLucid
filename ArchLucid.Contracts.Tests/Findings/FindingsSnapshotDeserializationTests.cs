using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Findings;

[Trait("Category", "Unit")]
public sealed class FindingsSnapshotDeserializationTests
{
    [Fact]
    public void Deserialize_null_findings_yields_empty_list_not_null()
    {
        const string json = """
            {
              "findingsSnapshotId": "00000000-0000-0000-0000-000000000001",
              "runId": "00000000-0000-0000-0000-000000000002",
              "contextSnapshotId": "00000000-0000-0000-0000-000000000003",
              "graphSnapshotId": "00000000-0000-0000-0000-000000000004",
              "createdUtc": "2026-10-15T00:00:00Z",
              "findings": null,
              "engineFailures": null,
              "checklistCoverage": null,
              "withheldFindings": null
            }
            """;

        FindingsSnapshot? snapshot =
            JsonSerializer.Deserialize<FindingsSnapshot>(json, ContractJson.CamelCaseCompact);

        snapshot.Should().NotBeNull();
        snapshot!.Findings.Should().NotBeNull().And.BeEmpty();
        snapshot.EngineFailures.Should().NotBeNull().And.BeEmpty();
        snapshot.ChecklistCoverage.Should().NotBeNull().And.BeEmpty();
        snapshot.WithheldFindings.Should().NotBeNull().And.BeEmpty();
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(2, true)]
    public void Deserialize_generationstatus_accepts_only_defined_status_ordinals(int ordinal, bool isValid)
    {
        string json = $$"""
            {
              "findingsSnapshotId": "00000000-0000-0000-0000-000000000001",
              "runId": "00000000-0000-0000-0000-000000000002",
              "contextSnapshotId": "00000000-0000-0000-0000-000000000003",
              "graphSnapshotId": "00000000-0000-0000-0000-000000000004",
              "createdUtc": "2026-10-15T00:00:00Z",
              "generationStatus": {{ordinal}},
              "findings": [],
              "engineFailures": [],
              "checklistCoverage": [],
              "withheldFindings": []
            }
            """;

        if (!isValid)
        {
            Action deserialize = () => JsonSerializer.Deserialize<FindingsSnapshot>(json, ContractJson.CamelCaseCompact);

            deserialize.Should().Throw<JsonException>().WithMessage("*Undefined FindingsSnapshotGenerationStatus value*");
            return;
        }

        FindingsSnapshot? snapshot =
            JsonSerializer.Deserialize<FindingsSnapshot>(json, ContractJson.CamelCaseCompact);

        snapshot.Should().NotBeNull();
        snapshot!.GenerationStatus.Should().Be(FindingsSnapshotGenerationStatus.Complete);
    }
}
