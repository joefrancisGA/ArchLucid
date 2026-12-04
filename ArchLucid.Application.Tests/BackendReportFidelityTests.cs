using ArchLucid.Application.Diffs;
using ArchLucid.Application.Evidence;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Manifest;

namespace ArchLucid.Application.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class BackendReportFidelityTests
{
    [Theory]
    [InlineData("\n")]
    [InlineData("\r")]
    [InlineData("\r\n")]
    public void Agent_diff_keeps_multiline_claims_and_warnings_in_their_bullets(string newline)
    {
        AgentResultDiffResult diff = new()
        {
            LeftRunId = "baseline",
            RightRunId = "comparison",
            AgentDeltas =
            [
                new AgentResultDelta
                {
                    AgentType = AgentType.Topology,
                    AddedClaims = [$"Claim title{newline}claim details"],
                    RemovedWarnings = [$"Agent warning{newline}warning details"],
                },
            ],
            Warnings = [$"Run warning{newline}run details"],
        };

        string report = new MarkdownAgentResultDiffSummaryFormatter().FormatMarkdown(diff);

        Assert.Contains("- Claim title claim details" + Environment.NewLine, report, StringComparison.Ordinal);
        Assert.Contains("- Agent warning warning details" + Environment.NewLine, report, StringComparison.Ordinal);
        Assert.Contains("- Run warning run details" + Environment.NewLine, report, StringComparison.Ordinal);
    }

    [Fact]
    public void Prior_manifest_summary_distinguishes_omitted_change_note_from_missing_stored_data()
    {
        string storedNote = "Stored change details " + new string('x', 240);
        GoldenManifest manifest = MakeManifest(storedNote);

        string summary = PriorManifestEvidenceMapper.Map(manifest).Summary;

        Assert.Contains("Change note omitted from this summary because it exceeds the length limit.", summary, StringComparison.Ordinal);
        Assert.DoesNotContain("Stored change details", summary, StringComparison.Ordinal);
        Assert.Equal(storedNote, manifest.Metadata.ChangeDescription);
    }

    [Fact]
    public void Prior_manifest_summary_includes_a_change_note_at_the_length_limit()
    {
        string storedNote = new('x', 240);

        string summary = PriorManifestEvidenceMapper.Map(MakeManifest(storedNote)).Summary;

        Assert.EndsWith("Change note: " + storedNote, summary, StringComparison.Ordinal);
    }

    private static GoldenManifest MakeManifest(string note) =>
        new()
        {
            SystemName = "Claims",
            Metadata = new ManifestMetadata { ManifestVersion = "v2", ChangeDescription = note },
        };
}
