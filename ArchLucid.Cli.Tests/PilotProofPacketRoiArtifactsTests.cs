using ArchLucid.Cli.Commands;
using ArchLucid.Contracts.Roi;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Cli")]
public sealed class PilotProofPacketRoiArtifactsTests
{
    [Theory]
    [InlineData("null")]
    [InlineData("17")]
    [InlineData("[]")]
    [InlineData("""{"metricKey":17,"label":"Bad key"}""")]
    [InlineData("""{"metricKey":"bad","label":false}""")]
    [InlineData("""{"metricKey":"bad","label":"Bad value","value":3}""")]
    [InlineData("""{"metricKey":"bad","label":"Bad citation","citation":[]}""")]
    [InlineData("""{"metricKey":"bad","label":"Bad kind","sourceKind":0}""")]
    public void TryParseRoiMetricSources_keeps_valid_rows_around_malformed_entries(string malformed)
    {
        string deltas = $$"""
            {"roiMetricSources":[
                {"metricKey":"hours","label":"Hours saved","value":"4","sourceKind":"CustomerProvided","citation":"customer"},
                {{malformed}},
                {"metricKey":"benchmark","label":"Benchmark","value":null,"sourceKind":null}
            ]}
            """;

        IReadOnlyList<RoiMetricSourceRow> rows = PilotProofPacketRoiArtifacts.TryParseRoiMetricSources(deltas);

        Assert.Equal(
            new[]
            {
                new RoiMetricSourceRow("hours", "Hours saved", "4", RoiMetricSourceKind.CustomerProvided, "customer"),
                new RoiMetricSourceRow("benchmark", "Benchmark", "", RoiMetricSourceKind.BenchmarkAssumption, ""),
            },
            rows);
    }

    [Fact]
    public void ResolveDisposition_holds_positive_savings_when_all_source_rows_are_malformed()
    {
        const string deltas = """
            {"estimatedUsdSavings":10,"extractorCollectionTimestampUtc":"2026-11-27T00:00:00Z",
             "roiMetricSources":[{"metricKey":"cost","label":"Cost","sourceKind":0}]}
            """;

        string disposition = PilotProofPacketRoiFreshnessEvaluator.ResolveDisposition(
            deltas, new DateTime(2026, 11, 28, 0, 0, 0, DateTimeKind.Utc));

        Assert.Equal("HOLD", disposition);
    }

    [Theory]
    [InlineData("2026-10-30T12:00:00.0000000", "PASS")]
    [InlineData("2026-10-30T11:59:59.9999999", "HOLD")]
    [InlineData("2026-11-29T12:00:00.0000001", "HOLD")]
    [InlineData("2026-10-30T08:00:00-04:00", "PASS")]
    public void Proof_packet_keeps_utc_cutoffs_for_offset_free_and_explicit_offset_timestamps(
        string timestamp, string expected)
    {
        string deltas = $$"""
            {"estimatedUsdSavings":10,"extractorCollectionTimestampUtc":"{{timestamp}}",
             "roiMetricSources":[{"metricKey":"cost","label":"Cost","sourceKind":"CustomerProvided"}]}
            """;

        string disposition = PilotProofPacketRoiFreshnessEvaluator.ResolveDisposition(
            deltas, new DateTime(2026, 11, 29, 12, 0, 0, DateTimeKind.Utc));

        Assert.Equal(expected, disposition);
    }

    [Fact]
    public async Task WriteAsync_writes_both_artifacts_from_valid_rows()
    {
        const string deltas = """
            {"roiMetricSources":[null,
                {"metricKey":"cost","label":"Monthly cost","value":"10","sourceKind":"CustomerProvided"}]}
            """;

        DirectoryInfo output = Directory.CreateTempSubdirectory("archlucid-roi-");
        try
        {
            await PilotProofPacketRoiArtifacts.WriteAsync(output.FullName, deltas, CancellationToken.None);
            Assert.Contains("Monthly cost | 10 | **CustomerProvided**", await File.ReadAllTextAsync(
                Path.Combine(output.FullName, "roi-metric-sources.md")));
            Assert.Contains("\"MetricKey\": \"cost\"", await File.ReadAllTextAsync(
                Path.Combine(output.FullName, "roi-metric-sources.json")));
        }
        finally
        {
            output.Delete(recursive: true);
        }
    }
}
