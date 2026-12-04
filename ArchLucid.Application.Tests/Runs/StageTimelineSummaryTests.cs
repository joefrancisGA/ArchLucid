using ArchLucid.Core.Persistence.ApplicationPorts.Runs;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Runs;

/// <summary>TB-250 stage timeline duration derivation.</summary>
[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class StageTimelineSummaryTests
{
    [Fact]
    public void ComputeDurationMs_returns_elapsed_milliseconds_when_completed()
    {
        DateTime started = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);
        DateTime completed = started.AddMilliseconds(1500.4);

        long? duration = StageTimelineSummary.ComputeDurationMs(started, completed);

        duration.Should().Be(1500);
    }

    [Fact]
    public void ComputeDurationMs_returns_null_when_not_completed()
    {
        DateTime started = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

        long? duration = StageTimelineSummary.ComputeDurationMs(started, null);

        duration.Should().BeNull();
    }

    [Fact]
    public void FromRow_serializes_offset_free_storage_timestamps_as_utc()
    {
        DateTime started = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Unspecified);
        DateTime completed = started.AddSeconds(2);
        StageTimelineSummary summary = StageTimelineSummary.FromRow("findings", started, completed, "succeeded");

        string json = System.Text.Json.JsonSerializer.Serialize(summary);
        json.Should().Contain("\"StartedUtc\":\"2026-06-01T12:00:00Z\"");
        json.Should().Contain("\"CompletedUtc\":\"2026-06-01T12:00:02Z\"");
        summary.DurationMs.Should().Be(2000);
    }

    [Fact]
    public void FromRow_keeps_an_unfinished_stage_open_with_a_utc_start()
    {
        DateTime started = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Unspecified);
        StageTimelineSummary summary = StageTimelineSummary.FromRow("findings", started, null, "running");

        summary.StartedUtc.Kind.Should().Be(DateTimeKind.Utc);
        summary.CompletedUtc.Should().BeNull();
        summary.DurationMs.Should().BeNull();
    }

    [Fact]
    public void FromRow_populates_duration_from_timestamps()
    {
        DateTime started = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);
        DateTime completed = started.AddSeconds(2);

        StageTimelineSummary summary = StageTimelineSummary.FromRow(
            "findings",
            started,
            completed,
            "succeeded");

        summary.StageName.Should().Be("findings");
        summary.OutcomeStatus.Should().Be("succeeded");
        summary.DurationMs.Should().Be(2000);
    }

    [Fact]
    public void ComputeDurationMs_rounds_half_milliseconds_up_and_clamps_clock_skew()
    {
        DateTime started = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

        StageTimelineSummary.ComputeDurationMs(started, started.AddMilliseconds(2.5)).Should().Be(3);
        StageTimelineSummary.ComputeDurationMs(started, started.AddMilliseconds(-2.5)).Should().Be(0);
    }
}
