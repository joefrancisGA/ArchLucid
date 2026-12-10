using System.Globalization;
using System.Text.Json;

using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Agents;

[Trait("Category", "Unit")]
public sealed class RunToolInvocationForensicsResponseDeserializationTests
{
    private const string PopulatedJson = """
        {
          "runId": "run-1",
          "hasStructuredToolCallLog": true,
          "hasTraceBlobPersistenceFailure": false,
          "completenessDisclaimer": "Trace rows only",
          "rows": [
            {
              "traceId": "trace-9",
              "taskId": "task-3",
              "agentType": "planner",
              "toolName": "search",
              "argsPreview": "query=inventory",
              "outcome": "ok",
              "durationMs": 42,
              "blobUploadFailed": false,
              "completenessNote": "args redacted",
              "invokedAtUtc": "2026-12-09T22:15:00Z"
            }
          ]
        }
        """;

    [Fact]
    public void Deserialize_null_rows_yields_empty_list_not_null()
    {
        const string json = """
            {
              "runId": "run-1",
              "rows": null
            }
            """;

        RunToolInvocationForensicsResponse? response =
            JsonSerializer.Deserialize<RunToolInvocationForensicsResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        response!.RunId.Should().Be("run-1");
        response.Rows.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_payload_uses_empty_defaults()
    {
        const string json = "{}";

        RunToolInvocationForensicsResponse? response =
            JsonSerializer.Deserialize<RunToolInvocationForensicsResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        response!.RunId.Should().BeEmpty();
        response.CompletenessDisclaimer.Should().BeEmpty();
        response.HasStructuredToolCallLog.Should().BeFalse();
        response.HasTraceBlobPersistenceFailure.Should().BeFalse();
        response.Rows.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_preserves_run_flags_and_forensic_row()
    {
        RunToolInvocationForensicsResponse? response =
            JsonSerializer.Deserialize<RunToolInvocationForensicsResponse>(PopulatedJson, ContractJson.Default);

        response.Should().NotBeNull();
        response!.RunId.Should().Be("run-1");
        response.HasStructuredToolCallLog.Should().BeTrue();
        response.HasTraceBlobPersistenceFailure.Should().BeFalse();
        response.CompletenessDisclaimer.Should().Be("Trace rows only");
        response.Rows.Should().ContainSingle();
        RunToolInvocationForensicRow row = response.Rows[0];
        row.TraceId.Should().Be("trace-9");
        row.TaskId.Should().Be("task-3");
        row.AgentType.Should().Be("planner");
        row.ToolName.Should().Be("search");
        row.ArgsPreview.Should().Be("query=inventory");
        row.Outcome.Should().Be("ok");
        row.DurationMs.Should().Be(42);
        row.BlobUploadFailed.Should().BeFalse();
        row.CompletenessNote.Should().Be("args redacted");
        // Z is UTC. RoundtripKind keeps that kind instead of converting to local.
        row.InvokedAtUtc.Should().Be(ParseUtc("2026-12-09T22:15:00Z"));
    }

    [Fact]
    public void Deserialize_round_trips_forensic_row()
    {
        RunToolInvocationForensicsResponse? response =
            JsonSerializer.Deserialize<RunToolInvocationForensicsResponse>(PopulatedJson, ContractJson.Default);

        response.Should().NotBeNull();
        string roundTrip = JsonSerializer.Serialize(response, ContractJson.Default);
        RunToolInvocationForensicsResponse? restored =
            JsonSerializer.Deserialize<RunToolInvocationForensicsResponse>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        restored!.RunId.Should().Be(response!.RunId);
        restored.HasStructuredToolCallLog.Should().Be(response.HasStructuredToolCallLog);
        restored.CompletenessDisclaimer.Should().Be(response.CompletenessDisclaimer);
        restored.Rows.Should().ContainSingle();
        RunToolInvocationForensicRow row = restored.Rows[0];
        row.TraceId.Should().Be(response.Rows[0].TraceId);
        row.ToolName.Should().Be(response.Rows[0].ToolName);
        row.DurationMs.Should().Be(response.Rows[0].DurationMs);
        row.CompletenessNote.Should().Be(response.Rows[0].CompletenessNote);
        row.InvokedAtUtc.Should().Be(response.Rows[0].InvokedAtUtc);
    }

    private static DateTime ParseUtc(string value)
    {
        return DateTime.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
    }
}
