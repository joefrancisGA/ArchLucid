using ArchLucid.Cli.Commands;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class BuyerProofEvidenceDiscoveryTests
{
    [Theory]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("{\"schema\":2}")]
    public void LoadDirectory_keeps_recognized_evidence_when_unrelated_json_has_a_different_shape(string ancillaryJson)
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory();

        try
        {
            File.WriteAllText(Path.Combine(directory.FullName, "ancillary.json"), ancillaryJson);
            File.WriteAllText(Path.Combine(directory.FullName, "paid-pilot-evidence.json"),
                """
                {
                  "schema": "archlucid.paid-pilot-evidence-ledger.v1",
                  "runId": "example-run",
                  "baselineSourceConfidence": { "level": "measured" },
                  "decisionChanged": {},
                  "sponsorActionTaken": { "action": "approved" }
                }
                """);

            BuyerProofEvidenceLedgerContext evidence = BuyerProofEvidenceLedgerParser.LoadDirectory(directory.FullName);

            Assert.Equal("example-run", evidence.RunId);
            Assert.True(evidence.PaidPilotLedgerPresent);
            Assert.True(evidence.PaidPilotBaselineConfidencePresent);
            Assert.True(evidence.PaidPilotDecisionChangedPresent);
            Assert.True(evidence.PaidPilotSponsorActionPresent);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
