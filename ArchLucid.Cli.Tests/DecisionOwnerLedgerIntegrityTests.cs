using ArchLucid.Cli.Commands;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class DecisionOwnerLedgerIntegrityTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Run_fails_when_an_attributed_change_has_no_decision_row(bool noChangeConfirmed)
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory();
        try
        {
            string root = directory.FullName;
            Directory.CreateDirectory(Path.Combine(root, "docs", "go-to-market", "templates"));
            Directory.CreateDirectory(Path.Combine(root, "fixtures", "decision-owner-scoreboard"));
            File.WriteAllText(Path.Combine(root, "docs", "go-to-market", "templates", "pilot-decision-ledger.template.json"), "{}");
            File.WriteAllText(Path.Combine(root, "fixtures", "decision-owner-scoreboard", "scoreboard-capture.template.json"), "{}");
            string ledger = Directory.CreateDirectory(Path.Combine(root, "ledgers")).FullName;
            string noChangeValue = noChangeConfirmed ? "true" : "false";
            File.WriteAllText(Path.Combine(ledger, "ledger.json"),
                $$"""
                {
                  "schema":"archlucid.pilot-decision-ledger.v1",
                  "noDecisionChangesConfirmed":{{noChangeValue}},
                  "decisionsUnderReview":[],
                  "decisionChanges":[{"decisionId":"d1","changedBecauseOfArchLucidFinding":true}]
                }
                """);

            DecisionOwnerScoreboardReport report = new DecisionOwnerScoreboardRunner().Run(
                root, new DecisionOwnerScoreboardOptions { LedgerDirectory = ledger }, new DecisionOwnerScoreboardRules());

            Assert.Equal(DecisionOwnerScoreboardVerdict.Fail, report.OverallVerdict);
            Assert.Contains(report.Checks, check => check.Name == "Accountability coverage"
                && check.Verdict == DecisionOwnerScoreboardVerdict.Fail);
            Assert.Contains("Sponsor render withheld", report.SponsorMarkdown, StringComparison.Ordinal);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public void DeriveOverallVerdict_preserves_case_insensitive_link_for_resolved_owner()
    {
        DecisionOwnerLedgerRecord record = new()
        {
            Decisions = [new() { DecisionId = "D1", DecisionOwner = "Owner", OwnerOutcome = "accepted" }],
            Changes = [new() { DecisionId = "d1", ChangedBecauseOfArchLucidFinding = true }],
        };
        DecisionOwnerScoreboardRules rules = new() { ResolvedOwnerOutcomes = ["accepted"] };
        IReadOnlyList<DecisionOwnerScoreboardRow> rows = DecisionOwnerScoreboardNormalizer.BuildRows(
            [record], rules, DateTime.UnixEpoch);

        Assert.Equal(DecisionOwnerScoreboardVerdict.Pass, DecisionOwnerScoreboardNormalizer.DeriveOverallVerdict(rows, [record], rules));
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("{\"schema\":2}")]
    public void LoadDirectory_skips_other_json_and_still_loads_the_decision_ledger(string ancillary)
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory();
        try
        {
            File.WriteAllText(Path.Combine(directory.FullName, "ancillary.json"), ancillary);
            File.WriteAllText(Path.Combine(directory.FullName, "ledger.json"),
                """{"schema":"archlucid.pilot-decision-ledger.v1","runId":"sample-run"}""");

            DecisionOwnerLedgerRecord ledger = Assert.Single(DecisionOwnerScoreboardParser.LoadDirectory(directory.FullName));

            Assert.Equal("sample-run", ledger.RunId);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
