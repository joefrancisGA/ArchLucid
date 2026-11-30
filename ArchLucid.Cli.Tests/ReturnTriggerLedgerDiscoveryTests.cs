using ArchLucid.Cli.Commands;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ReturnTriggerLedgerDiscoveryTests
{
    [Theory]
    [InlineData("[]")]
    [InlineData("{\"schema\":42}")]
    public void LoadDirectory_ignores_unrelated_valid_json(string unrelated)
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory();
        try
        {
            File.WriteAllText(Path.Combine(directory.FullName, "other.json"), unrelated);
            File.WriteAllText(Path.Combine(directory.FullName, "session.json"),
                """{"schema":"archlucid.principal-architect-session.v1","sessionId":"example","reuseIntent":"yes"}""");

            ReturnTriggerTelemetrySessionRecord session = Assert.Single(ReturnTriggerTelemetrySessionParser.LoadDirectory(directory.FullName));
            Assert.Equal("example", session.SessionId);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Theory]
    [InlineData("null", false, false)]
    [InlineData("{}", false, false)]
    [InlineData("{\"primaryTriggerCode\":\"unknown\"}", false, false)]
    [InlineData("{\"primaryTriggerCode\":\"d1\"}", true, false)]
    [InlineData("{\"primaryTriggerCode\":\"D8\"}", false, true)]
    public void LoadDirectory_does_not_treat_missing_assessment_as_a_dismissal(string assessment, bool dismissed, bool notDismissed)
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory();
        try
        {
            File.WriteAllText(Path.Combine(directory.FullName, "session.json"),
                "{\"schema\":\"archlucid.principal-architect-dismissal-log.v1\",\"dismissalAssessment\":" + assessment + "}");

            ReturnTriggerTelemetrySessionRecord session = Assert.Single(ReturnTriggerTelemetrySessionParser.LoadDirectory(directory.FullName));
            Assert.Equal(dismissed, session.DismissalObserved);
            Assert.Equal(notDismissed, session.NoDismissalObserved);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Theory]
    [InlineData("null")]
    [InlineData("{\"day30\":null}")]
    public void LoadDirectory_keeps_a_reuse_tracker_with_unavailable_follow_up(string followUp)
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory();
        try
        {
            File.WriteAllText(Path.Combine(directory.FullName, "session.json"),
                "{\"schema\":\"archlucid.pilot-reuse-cohort-tracker.v1\",\"followUp\":" + followUp + "}");

            ReturnTriggerTelemetrySessionRecord session = Assert.Single(ReturnTriggerTelemetrySessionParser.LoadDirectory(directory.FullName));
            Assert.NotEqual("yes", session.ReuseIntent);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
