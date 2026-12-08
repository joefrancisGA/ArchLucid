using ArchLucid.Core.InfraEvidence.Temporal;

using FluentAssertions;

using static ArchLucid.Core.InfraEvidence.Temporal.MaintenanceWindowInstantClassification;

namespace ArchLucid.Core.Tests.InfraEvidence.Temporal;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class MaintenanceWindowInstantClassificationTests
{
    private static readonly DateTimeOffset Start = new(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Classifies_half_open_window_inclusive_start_exclusive_end()
    {
        WindowBounds window = new(Start, Start.AddHours(1));

        Classify([window], Start).Should().Be(Placement.InsideSingleWindow);
        Classify([window], Start.AddHours(1).AddTicks(-1)).Should().Be(Placement.InsideSingleWindow);
        Classify([window], Start.AddHours(1)).Should().Be(Placement.OutsideAllWindows);
        Classify([window], Start.AddHours(-1)).Should().Be(Placement.OutsideAllWindows);
    }

    [Fact]
    public void Overlapping_windows_report_ambiguous_overlap()
    {
        WindowBounds first = new(Start, Start.AddHours(2));
        WindowBounds second = new(Start.AddHours(1), Start.AddHours(3));

        Classify([first, second], Start.AddMinutes(90)).Should().Be(Placement.AmbiguousOverlap);
    }

    [Fact]
    public void Non_utc_or_malformed_windows_are_ignored()
    {
        WindowBounds invalid = new(Start, Start);

        Classify([invalid], Start).Should().Be(Placement.OutsideAllWindows);
        Classify([], Start).Should().Be(Placement.OutsideAllWindows);
    }
}