using System.Text;
using System.Text.Json;

using ArchLucid.Contracts.Roi;

namespace ArchLucid.Cli.Commands;

/// <summary>Writes ROI source artifacts for <c>archlucid pilot proof-packet</c>.</summary>
internal static class PilotProofPacketRoiArtifacts
{
    private static readonly UTF8Encoding Utf8NoBom = new(false);

    private static readonly JsonSerializerOptions JsonWrite = new() { WriteIndented = true };

    internal static async Task WriteAsync(string outputDirectory, string deltasJson, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(outputDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(deltasJson);

        IReadOnlyList<RoiMetricSourceRow> rows = TryParseRoiMetricSources(deltasJson);

        if (rows.Count == 0)
            return;

        string mdPath = Path.Combine(outputDirectory, "roi-metric-sources.md");
        StringBuilder sb = new();
        sb.AppendLine("# ROI metric sources");
        sb.AppendLine();
        AppendFreshnessSection(sb, deltasJson);
        AppendRoiMarkdownSection(sb, rows);
        await File.WriteAllTextAsync(mdPath, sb.ToString(), Utf8NoBom, cancellationToken);

        string jsonPath = Path.Combine(outputDirectory, "roi-metric-sources.json");
        string json = JsonSerializer.Serialize(
            new
            {
                schema = "archlucid.proof-packet.roi-metric-sources.v1",
                rows,
            },
            JsonWrite);
        await File.WriteAllTextAsync(jsonPath, json, Utf8NoBom, cancellationToken);
    }

    internal static bool TryResolvePilotStrictSatisfied(string deltasJson)
    {
        using JsonDocument doc = JsonDocument.Parse(deltasJson);
        JsonElement root = doc.RootElement;

        if (!root.TryGetProperty("proofPackageCompleteness", out JsonElement proof))
            return true;

        if (proof.TryGetProperty("agentOutputPilotStrictEvidenceSatisfied", out JsonElement strict)
            && strict.ValueKind == JsonValueKind.False)
            return false;

        return true;
    }

    internal static IReadOnlyList<RoiMetricSourceRow> TryParseRoiMetricSources(string deltasJson)
    {
        using JsonDocument doc = JsonDocument.Parse(deltasJson);
        JsonElement root = doc.RootElement;

        if (!root.TryGetProperty("roiMetricSources", out JsonElement sources)
            || sources.ValueKind != JsonValueKind.Array)
            return [];

        List<RoiMetricSourceRow> rows = [];

        foreach (JsonElement row in sources.EnumerateArray())
        {
            if (row.ValueKind != JsonValueKind.Object
                || !TryReadRoiString(row, "metricKey", out string? metricKey)
                || !TryReadRoiString(row, "label", out string? label)
                || !TryReadRoiString(row, "value", out string? value)
                || !TryReadRoiString(row, "citation", out string? citation)
                || !TryReadRoiString(row, "sourceKind", out string? kindText)
                || string.IsNullOrWhiteSpace(metricKey)
                || string.IsNullOrWhiteSpace(label))
            {
                continue;
            }

            RoiMetricSourceKind kind = RoiMetricSourceKind.BenchmarkAssumption;
            if (!string.IsNullOrWhiteSpace(kindText)
                && ArchLucid.Contracts.Serialization.DefinedEnum.TryParse(kindText, ignoreCase: true, out RoiMetricSourceKind parsed))
            {
                kind = parsed;
            }

            rows.Add(new RoiMetricSourceRow(metricKey, label, value ?? string.Empty, kind, citation ?? string.Empty));
        }

        return rows;
    }

    private static bool TryReadRoiString(JsonElement row, string property, out string? value)
    {
        value = null;
        if (!row.TryGetProperty(property, out JsonElement element) || element.ValueKind == JsonValueKind.Null)
            return true;

        if (element.ValueKind != JsonValueKind.String)
            return false;

        value = element.GetString();
        return true;
    }

    private static void AppendFreshnessSection(StringBuilder sb, string deltasJson)
    {
        string disposition = PilotProofPacketRoiFreshnessEvaluator.ResolveDisposition(deltasJson, TimeProvider.System.GetUtcNow().UtcDateTime);

        sb.AppendLine($"**ROI source freshness disposition:** **{disposition}**");
        sb.AppendLine();

        string line = PilotProofPacketRoiFreshnessEvaluator.BuildLimitationsLine(deltasJson, TimeProvider.System.GetUtcNow().UtcDateTime);

        if (!string.IsNullOrWhiteSpace(line))
        {
            sb.AppendLine($"- {line}");
            sb.AppendLine();
        }
    }

    private static void AppendRoiMarkdownSection(StringBuilder sb, IReadOnlyList<RoiMetricSourceRow> rows)
    {
        sb.AppendLine("## ROI and cost source classification");
        sb.AppendLine();
        sb.AppendLine(
            "Every dollar or hours-saved line below carries an explicit source kind. "
            + "Treat **BenchmarkAssumption** and **NotEstimated** rows as illustrative — not realized customer outcomes.");
        sb.AppendLine();
        sb.AppendLine("| Metric | Value | Source | Citation |");
        sb.AppendLine("| --- | --- | --- | --- |");

        foreach (RoiMetricSourceRow row in rows)
        {
            sb.Append("| ");
            sb.Append(row.DisplayLabel.Replace("|", "/", StringComparison.Ordinal));
            sb.Append(" | ");
            sb.Append(row.ValueSummary.Replace("|", "/", StringComparison.Ordinal));
            sb.Append(" | **");
            sb.Append(row.SourceKind);
            sb.Append("** | ");
            sb.Append(row.CitationDetail.Replace("|", "/", StringComparison.Ordinal));
            sb.AppendLine(" |");
        }

        sb.AppendLine();
    }
}
