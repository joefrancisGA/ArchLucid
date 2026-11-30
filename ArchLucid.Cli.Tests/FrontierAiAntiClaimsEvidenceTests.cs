using ArchLucid.Cli.Commands;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class FrontierAiAntiClaimsEvidenceTests
{
    [Theory]
    [InlineData(" | ", false)]
    [InlineData(" pending |", false)]
    [InlineData(" N |", false)]
    [InlineData(" Y | extra |", false)]
    [InlineData("", false)]
    [InlineData(" Y |", true)]
    [InlineData(" y |", true)]
    public void ParseSessions_requires_explicit_approval_without_hiding_incomplete_rows(string tail, bool ok)
    {
        string markdown = "## Session log\n| session-1 | 2026-06-10 | fixture | Simulator | 42 | 35 | measured | 1 | PASS | 4 | none | packaging |" + tail;

        FrontierAiScoreboardSessionRow row = Assert.Single(FrontierAiScoreboardParser.ParseSessions(markdown));

        Assert.Equal("session-1", row.SessionLabel);
        Assert.Equal(ok, row.AntiClaimsOk);
    }

    [Theory]
    [InlineData("pending", false)]
    [InlineData("Y", true)]
    public void Run_readiness_requires_approval_for_every_session(string approval, bool approved)
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory();
        try
        {
            string path = Path.Combine(directory.FullName, "scoreboard.md");
            File.WriteAllText(path,
                $$"""
                ## Session log
                | session-1 | 2026-06-10 | fixture | Simulator | 42 | 35 | measured | 1 | PASS | 4 | none | packaging | {{approval}} |
                | session-2 | 2026-06-11 | fixture | Simulator | 42 | 35 | measured | 1 | PASS | 4 | none | packaging | Y |
                | session-3 | 2026-06-12 | fixture | Simulator | 42 | 35 | measured | 1 | PASS | 4 | none | packaging | Y |
                """);
            FrontierAiBaselineReport report = new FrontierAiBaselineRunner().Run(
                directory.FullName, new FrontierAiBaselineOptions { ScoreboardPath = path });

            FrontierAiBaselineCheckResult check = Assert.Single(report.Checks, item => item.Name == "Anti-claims audit");
            Assert.Equal(approved ? FrontierAiBaselineVerdict.Pass : FrontierAiBaselineVerdict.Fail, check.Verdict);
            Assert.NotNull(report.CohortMetrics);
            Assert.Equal(approved, report.CohortMetrics.MessagingReady);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
