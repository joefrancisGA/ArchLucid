using System.Text.Json;

using ArchLucid.Cli.Stack.Doctor;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class StackDoctorMultilineReportTests
{
    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    [InlineData("\r")]
    public void Markdown_keeps_multiline_step_output_inside_one_row_and_json_keeps_the_original(string newline)
    {
        string detail = "stdout" + newline + "stderr|detail";
        StackDoctorReport report = new()
        {
            Profile = StackDoctorProfile.FirstPilotMinimum,
            RepositoryRoot = "example",
            GeneratedUtc = new DateTime(2026, 7, 7, 12, 0, 0, DateTimeKind.Utc),
            OverallVerdict = StackDoctorVerdict.Warn,
            Steps =
            [
                new StackDoctorStepResult
                {
                    StepId = "preflight",
                    DisplayName = "Preflight",
                    Verdict = StackDoctorVerdict.Warn,
                    Detail = detail,
                },
            ],
        };

        string markdown = StackDoctorReportFormatter.ToMarkdown(report);
        Assert.Contains("| Preflight | Warn | stdout stderr/detail |", markdown, StringComparison.Ordinal);

        using JsonDocument json = JsonDocument.Parse(StackDoctorReportFormatter.ToJson(report));
        Assert.Equal(detail, json.RootElement.GetProperty("steps")[0].GetProperty("detail").GetString());
    }
}
