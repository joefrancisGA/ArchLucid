using System.Globalization;
using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class PreviewRecurrenceScheduleRunsResponseDeserializationTests
{
    [Fact]
    public void Deserialize_null_next_run_utc_yields_empty_list_not_null()
    {
        const string json = """
            {
              "isValid": true,
              "nextRunUtc": null
            }
            """;

        PreviewRecurrenceScheduleRunsResponse response =
            JsonSerializer.Deserialize<PreviewRecurrenceScheduleRunsResponse>(json, ContractJson.Default)!;

        response.NextRunUtc.Should().NotBeNull().And.BeEmpty();
        response.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Deserialize_omitted_next_run_utc_preserves_validation_error()
    {
        const string json = """
            {
              "isValid": false,
              "validationError": "Schedule has no future occurrence."
            }
            """;

        PreviewRecurrenceScheduleRunsResponse response =
            JsonSerializer.Deserialize<PreviewRecurrenceScheduleRunsResponse>(json, ContractJson.Default)!;

        response.IsValid.Should().BeFalse();
        response.ValidationError.Should().Be("Schedule has no future occurrence.");
        response.NextRunUtc.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_round_trips_upcoming_run_instants()
    {
        const string json = """
            {
              "isValid": true,
              "validationError": null,
              "nextRunUtc": [ "2026-08-01T00:00:00Z", "2026-09-01T00:00:00Z" ]
            }
            """;

        PreviewRecurrenceScheduleRunsResponse response =
            JsonSerializer.Deserialize<PreviewRecurrenceScheduleRunsResponse>(json, ContractJson.Default)!;

        DateTime first = DateTime.Parse(
            "2026-08-01T00:00:00Z",
            CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind);
        DateTime second = DateTime.Parse(
            "2026-09-01T00:00:00Z",
            CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind);
        response.NextRunUtc.Should().Equal(first, second);
        response.ValidationError.Should().BeNull();

        string roundTrip = JsonSerializer.Serialize(response, ContractJson.Default);
        PreviewRecurrenceScheduleRunsResponse restored =
            JsonSerializer.Deserialize<PreviewRecurrenceScheduleRunsResponse>(roundTrip, ContractJson.Default)!;

        restored.IsValid.Should().BeTrue();
        restored.NextRunUtc.Should().Equal(response.NextRunUtc);
    }
}