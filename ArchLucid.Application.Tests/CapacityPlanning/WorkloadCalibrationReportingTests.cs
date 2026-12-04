using System.Globalization;

using ArchLucid.Application.CapacityPlanning;
using FluentAssertions;

namespace ArchLucid.Application.Tests.CapacityPlanning;

[Trait("Category", "Unit")]
public sealed class WorkloadCalibrationReportingTests
{
    [Fact]
    public void Import_requires_matching_cohort_and_isolated_operation()
    {
        const string json = """
            {"SchemaVersion":1,"Revision":"rev1","Workload":"ArchitectureReview",
             "WorkUnits":10,"CpuSeconds":20,"WorkerSeconds":30,
             "MemoryObservedGiB":2,"MemoryIsTruePeak":false,"MeasurementScope":"ISOLATED_OPERATION"}
            """;
        var accepted = WorkloadCalibrationImport.Parse(json, "ArchitectureReview", "rev1");
        accepted.Accepted.Should().BeTrue();
        accepted.Assessment.CpuSecondsPerUnit.Should().Be(2m);
        accepted.Assessment.Status.Should().Be("MEMORY_NOT_PEAK");
        WorkloadCalibrationImport.Parse(json, "Retrieval", "rev1").Accepted.Should().BeFalse();
        WorkloadCalibrationImport.Parse(json.Replace("ISOLATED_OPERATION", "PROCESS_WIDE"),
            "ArchitectureReview", "rev1").Accepted.Should().BeFalse();
    }

    [Fact]
    public void Import_fails_closed_on_malformed_or_extra_fields()
    {
        WorkloadCalibrationImport.Parse("{", "x", "rev").Accepted.Should().BeFalse();
        WorkloadCalibrationImport.Parse(new string('a', 65537), "x", "rev")
            .Status.Should().Be("ARTIFACT_TOO_LARGE");
        const string extra = """
            {"SchemaVersion":1,"Revision":"rev","Workload":"x",
            "WorkUnits":1,"CpuSeconds":1,"WorkerSeconds":1,"MemoryObservedGiB":1,
            "MemoryIsTruePeak":true,"MeasurementScope":"ISOLATED_OPERATION","Unknown":9}
            """;
        WorkloadCalibrationImport.Parse(extra, "x", "rev").Accepted.Should().BeFalse();
    }

    [Fact]
    public void Markdown_report_is_independent_of_current_culture()
    {
        var report = WorkloadForecastReport.Build([new("rev1", "review", "cpu", "seconds", 1.625m, 2m)], 10m);
        CultureInfo original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            string us = WorkloadForecastReport.ToMarkdown(report);
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");

            WorkloadForecastReport.ToMarkdown(report).Should().Be(us);
            us.Should().Contain("| 1.625 | 2 | 0.375 | 18.750 |");
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public void Error_report_is_versioned_and_never_invents_zero_denominator_percentage()
    {
        var report = WorkloadForecastReport.Build(
            [new("rev1", "review", "cpu", "seconds", 8m, 10m),
             new("rev1", "review", "memory", "GiB", 2m, 0m)], 10m);
        report.Rows[0].AdvisoryExceeded.Should().BeTrue();
        report.Rows[1].AbsolutePercentageError.Should().BeNull();
        WorkloadForecastReport.ToJson(report).Should().Contain("SchemaVersion");
        WorkloadForecastReport.ToMarkdown(report).Should().Contain("n/a");
    }

    [Fact]
    public void Build_keeps_the_advisory_clear_at_the_exact_forecast_error_threshold()
    {
        var atLimit = WorkloadForecastReport.Build(
            [new("rev1", "review", "cpu", "seconds", 110m, 100m)], 10m);
        var aboveLimit = WorkloadForecastReport.Build(
            [new("rev1", "review", "cpu", "seconds", 111m, 100m)], 10m);

        var atLimitRow = Assert.Single(atLimit.Rows);
        var aboveLimitRow = Assert.Single(aboveLimit.Rows);
        atLimitRow.AbsolutePercentageError.Should().Be(10m);
        atLimitRow.AdvisoryExceeded.Should().BeFalse();
        aboveLimitRow.AbsolutePercentageError.Should().Be(11m);
        aboveLimitRow.AdvisoryExceeded.Should().BeTrue();
    }

}
