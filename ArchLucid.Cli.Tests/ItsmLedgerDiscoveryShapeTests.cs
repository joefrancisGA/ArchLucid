using ArchLucid.Cli.Commands;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ItsmLedgerDiscoveryShapeTests
{
    [Theory]
    [InlineData("[]")]
    [InlineData("{\"schema\":42}")]
    [InlineData("{\"schema\":\"archlucid.paid-pilot-evidence-ledger.v1\",\"blockers\":[null,{\"category\":true}]}")]
    public void AggregateTriggers_keeps_valid_connector_evidence_in_a_mixed_directory(string otherJson)
    {
        DirectoryInfo root = Directory.CreateTempSubdirectory();
        try
        {
            string ledgerDir = Directory.CreateDirectory(Path.Combine(root.FullName, "ledgers")).FullName;
            File.WriteAllText(Path.Combine(ledgerDir, "other.json"), otherJson);
            File.WriteAllText(Path.Combine(ledgerDir, "valid.json"),
                """{"schema":"archlucid.paid-pilot-evidence-ledger.v1","paidPilot":true,"blockers":[{"category":"connector-gap"}]}""");
            File.WriteAllText(Path.Combine(ledgerDir, "unpaid.json"),
                """{"schema":"archlucid.paid-pilot-evidence-ledger.v1","paidPilot":false,"blockers":[{"category":"connector-gap"}]}""");

            ItsmPullForwardTriggerCounts counts = ItsmPullForwardEvidenceParser.AggregateTriggers(
                root.FullName, new ItsmPullForwardOptions { LedgerDirectory = ledgerDir });

            Assert.Equal(1, counts.ConnectorPrimaryBlockerPilotCount);
            Assert.Equal(1, counts.ActivatedTriggerCount);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}
