using ArchLucid.Application.Pilots;

namespace ArchLucid.Application.Tests.Pilots;

[Trait("Category", "Unit")]
public sealed class PilotFindingsTotalSourceRegressionTests
{
    [Theory]
    [InlineData(true, "`FindingsSnapshot.Findings` (unmuted only)")]
    [InlineData(false, "`ArchitectureRunDetail.Results[*].Findings` (unmuted only)")]
    public void Populated_severity_buckets_keep_their_attested_source(bool fromSnapshot, string expected)
    {
        PilotRunDeltas deltas = new()
        {
            TopFindingId = "finding-one",
            FindingsCountsFromSnapshot = fromSnapshot,
            FindingsBySeverity = [new KeyValuePair<string, int>("Warning", 1)],
        };

        Assert.Equal(expected, PilotRunDeltasFindingsEmptySeverityHonesty.ResolveFindingsTotalSourceList(deltas));
        Assert.Equal("1", PilotRunDeltasFindingsTotalFormatter.FormatFindingsTotal(deltas));
    }

    [Fact]
    public void Material_finding_without_buckets_remains_unattested()
    {
        PilotRunDeltas deltas = new()
        {
            TopFindingId = "finding-one",
            FindingsCountsFromSnapshot = true,
        };

        Assert.Equal("Findings by severity was not attested.",
            PilotRunDeltasFindingsEmptySeverityHonesty.ResolveFindingsTotalSourceList(deltas));
    }
}
