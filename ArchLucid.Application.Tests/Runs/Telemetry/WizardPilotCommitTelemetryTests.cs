using System.Diagnostics.Metrics;

using ArchLucid.Application.Runs.Telemetry;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Requests;
using ArchLucid.Core.Diagnostics;
using ArchLucid.Persistence.Models;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Runs.Telemetry;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class WizardPilotCommitTelemetryTests
{
    [Theory]
    [InlineData("wizard", true)]
    [InlineData("Wizard", true)]
    [InlineData("cli", false)]
    [InlineData(null, false)]
    public void ShouldRecord_matches_request_source(string? requestSource, bool expected)
    {
        ArchitectureRequest request = new() { RequestSource = requestSource };

        WizardPilotCommitTelemetry.ShouldRecord(request).Should().Be(expected);
    }

    [Fact]
    public void ComputeElapsedMinutesUtc_clamps_negative_deltas_to_zero()
    {
        DateTime created = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);
        DateTime committed = created.AddMinutes(-5);

        WizardPilotCommitTelemetry.ComputeElapsedMinutesUtc(created, committed).Should().Be(0);
    }

    [Fact]
    public void NormalizePresetUsed_maps_known_tokens_and_unknown_fallback()
    {
        WizardPilotCommitTelemetry.NormalizePresetUsed("greenfield").Should().Be("greenfield");
        WizardPilotCommitTelemetry.NormalizePresetUsed(" legacy ").Should().Be("unknown");
        WizardPilotCommitTelemetry.NormalizePresetUsed(null).Should().Be("unknown");
    }

    [Fact]
    public void NormalizeExecutionMode_uses_lowercase_enum_name()
    {
        WizardPilotCommitTelemetry.NormalizeExecutionMode(StructuralExecutionMode.Real).Should().Be("real");
    }

    [Fact]
    public void RecordIfWizardSourced_skips_non_wizard_requests()
    {
        ArchitectureRequest request = new() { RequestSource = "cli" };
        RunRecord runRecord = new()
        {
            CreatedUtc = new DateTime(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc),
            StructuralExecutionMode = StructuralExecutionMode.Simulator,
        };

        Action act = () =>
            WizardPilotCommitTelemetry.RecordIfWizardSourced(
                request,
                runRecord,
                new DateTime(2026, 6, 1, 12, 15, 0, DateTimeKind.Utc));

        act.Should().NotThrow();
    }

    [Theory]
    [InlineData("quick-review")]
    [InlineData(" QUICK-REVIEW ")]
    public void NormalizePresetUsed_keeps_first_run_quick_review_distinct(string preset)
    {
        WizardPilotCommitTelemetry.NormalizePresetUsed(preset).Should().Be("quick-review");
    }

    [Fact]
    public void RecordIfWizardSourced_tags_quick_review_measurement()
    {
        const double elapsedMinutes = 17.375;
        DateTime created = new(2026, 11, 30, 12, 0, 0, DateTimeKind.Utc);
        List<(double Minutes, string? Preset, string? Mode)> measurements = [];
        Histogram<double> histogram = ArchLucidInstrumentation.WizardToCommittedMinutes;

        using MeterListener listener = new();
        listener.InstrumentPublished = (instrument, activeListener) =>
        {
            if (ReferenceEquals(instrument, histogram))
                activeListener.EnableMeasurementEvents(instrument);
        };
        listener.SetMeasurementEventCallback<double>((_, value, tags, _) =>
        {
            if (value != elapsedMinutes)
                return;

            string? preset = null;
            string? mode = null;

            foreach (KeyValuePair<string, object?> tag in tags)
            {
                if (tag.Key == "preset_used")
                    preset = tag.Value as string;
                else if (tag.Key == "execution_mode")
                    mode = tag.Value as string;
            }

            measurements.Add((value, preset, mode));
        });
        listener.Start();

        WizardPilotCommitTelemetry.RecordIfWizardSourced(
            new ArchitectureRequest { RequestSource = "wizard", WizardPresetUsed = "quick-review" },
            new RunRecord { CreatedUtc = created, StructuralExecutionMode = StructuralExecutionMode.Simulator },
            created.AddMinutes(elapsedMinutes));

        measurements.Should().ContainSingle().Which.Should().Be((elapsedMinutes, "quick-review", "simulator"));
    }
}
