using System.Globalization;
using System.Text;
using System.Text.Json;

namespace ArchLucid.Cli.Commands;

/// <summary>
///     <c>archlucid real-llm-evidence summarize --from-json</c> — internal release / QA summary from a captured fixture
///     (no cloud calls).
/// </summary>
internal static class RealLlmEvidenceSummarizeCommand
{
    public static async Task<int> RunAsync(string[] args, CancellationToken cancellationToken = default)
    {
        if (args is null)
            throw new ArgumentNullException(nameof(args));

        string? path = null;

        for (int i = 0; i < args.Length; i++)
        {
            string token = args[i];

            if (string.Equals(token, "--from-json", StringComparison.OrdinalIgnoreCase))
            {
                if (i + 1 >= args.Length)
                {
                    await Console.Error.WriteLineAsync("Missing value for --from-json.");

                    return CliExitCode.UsageError;
                }

                path = args[++i];

                continue;
            }

            await Console.Error.WriteLineAsync($"Unexpected argument: {token}");

            return CliExitCode.UsageError;
        }

        if (string.IsNullOrWhiteSpace(path))
        {
            await Console.Error.WriteLineAsync("Usage: archlucid real-llm-evidence summarize --from-json <path>");

            return CliExitCode.UsageError;
        }

        if (!File.Exists(path))
        {
            await Console.Error.WriteLineAsync($"File not found: {path}");

            return CliExitCode.UsageError;
        }

        string json = await File.ReadAllTextAsync(path, cancellationToken);

        (int exit, string md) = Summarize(json);

        Console.Write(md);

        return exit;
    }

    /// <summary>Used by CLI tests without touching the file system.</summary>
    internal static (int ExitCode, string Markdown) Summarize(string json)
    {
        try
        {
            using JsonDocument doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
                throw new JsonException("Evidence must be an object.");

            return SummarizeObject(doc.RootElement);
        }
        catch (JsonException)
        {
            const string invalid = """
                                   ## Real-LLM session evidence — summary

                                   **Evidence posture:** `INCOMPLETE` — invalid evidence JSON or field types.

                                   """;
            return (CliExitCode.OperationFailed, invalid + Environment.NewLine);
        }
    }

    private static (int ExitCode, string Markdown) SummarizeObject(JsonElement root)
    {
        bool simulatorOnly = ReadFlag(root, "simulatorOnlyRelease");

        if (simulatorOnly)
        {
            const string md = """
                              ## Real-LLM session evidence — summary

                              **Posture:** `SKIPPED` — release is marked **simulator-only**; do not imply hosted real-LLM validation for this cut.

                              """;

            return (CliExitCode.Success, md);
        }

        bool redactionEnabled = ReadFlag(root, "promptRedactionEnabled");
        bool rawPromptIncluded = ReadFlag(root, "rawPromptIncludedInExport");
        string? deployment = ReadOptionalText(root, "deploymentId");
        string? model = ReadOptionalText(root, "modelLabel");
        int inputTok = ReadOptionalCount(root, "inputTokens");
        int outputTok = ReadOptionalCount(root, "outputTokens");
        decimal? cost = root.TryGetProperty("totalCostUsd", out JsonElement c)
            && c.ValueKind == JsonValueKind.Number && c.TryGetDecimal(out decimal amount) ? amount : null;

        string? gate = ReadOptionalText(root, "qualityGateOutcome");
        int findings = ReadOptionalCount(root, "committedFindingsCount");
        bool chain = ReadFlag(root, "topFindingEvidenceChainResolved");
        string? report = ReadOptionalText(root, "reportRelativePath");

        List<string> gaps = [];

        if (string.IsNullOrWhiteSpace(deployment))
            gaps.Add("deployment id missing");

        if (cost is null)
            gaps.Add("total cost USD missing");

        if (string.IsNullOrWhiteSpace(gate))
            gaps.Add("quality gate outcome missing");
        else if (!IsPassingQualityGateOutcome(gate))
            gaps.Add(FormattableString.Invariant($"quality gate outcome not passing: {gate}"));

        if (inputTok < 0 || outputTok < 0)
            gaps.Add("token totals incomplete");

        if (findings < 0)
            gaps.Add("committed findings count missing");

        if (!chain)
            gaps.Add("top finding evidence chain not resolved");

        if (rawPromptIncluded && !redactionEnabled)
            gaps.Add("raw prompt included while redaction disabled — unsafe for broad sharing");

        string posture = gaps.Count == 0 ? "COMPLETE" : "INCOMPLETE";

        StringBuilder sb = new();
        sb.AppendLine("## Real-LLM session evidence — summary");
        sb.AppendLine();
        sb.AppendLine(CultureInfo.InvariantCulture, $"**Evidence posture:** `{posture}`");
        sb.AppendLine();
        sb.AppendLine("| Field | Value |");
        sb.AppendLine("| --- | --- |");
        sb.AppendLine(CultureInfo.InvariantCulture, $"| Prompt redaction policy enabled (export) | `{redactionEnabled}` |");
        sb.AppendLine(CultureInfo.InvariantCulture, $"| Raw prompt bytes in export | `{rawPromptIncluded}` |");
        sb.AppendLine(CultureInfo.InvariantCulture, $"| Deployment | `{deployment ?? "(missing)"}` |");
        sb.AppendLine(CultureInfo.InvariantCulture, $"| Model label | `{model ?? "(not specified)"}` |");
        sb.AppendLine(CultureInfo.InvariantCulture, $"| Input / output tokens | `{inputTok}` / `{outputTok}` |");
        sb.AppendLine(CultureInfo.InvariantCulture, $"| Total cost (USD) | `{cost?.ToString(CultureInfo.InvariantCulture) ?? "(missing)"}` |");
        sb.AppendLine(CultureInfo.InvariantCulture, $"| Quality gate outcome | `{gate ?? "(missing)"}` |");
        sb.AppendLine(CultureInfo.InvariantCulture, $"| Committed findings count | `{findings}` |");
        sb.AppendLine(CultureInfo.InvariantCulture, $"| Top finding evidence chain resolved | `{chain}` |");
        sb.AppendLine(CultureInfo.InvariantCulture, $"| Report path (relative) | `{report ?? "(not specified)"}` |");
        sb.AppendLine();

        if (gaps.Count > 0)
        {
            sb.AppendLine("### Gaps");
            sb.AppendLine();

            foreach (string gap in gaps)
            {
                sb.Append("- ");
                sb.AppendLine(gap);
            }

            sb.AppendLine();
        }

        sb.AppendLine(
            "_Tooling summary only — not a buyer-facing attestation. Never paste raw prompts or secrets into tickets._");
        sb.AppendLine();

        int code = gaps.Count == 0 ? CliExitCode.Success : CliExitCode.OperationFailed;

        return (code, sb.ToString());
    }

    private static bool ReadFlag(JsonElement root, string property)
    {
        if (!root.TryGetProperty(property, out JsonElement value))
            return false;

        return value.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => throw new JsonException("Expected a boolean evidence field."),
        };
    }

    private static string? ReadOptionalText(JsonElement root, string property)
    {
        if (!root.TryGetProperty(property, out JsonElement value) || value.ValueKind == JsonValueKind.Null)
            return null;

        return value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : throw new JsonException("Expected a text evidence field.");
    }

    private static int ReadOptionalCount(JsonElement root, string property)
    {
        if (!root.TryGetProperty(property, out JsonElement value))
            return -1;

        return value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int count)
            ? count
            : throw new JsonException("Expected an integer evidence field.");
    }

    private static bool IsPassingQualityGateOutcome(string gate)
    {
        return string.Equals(gate, "pass", StringComparison.OrdinalIgnoreCase)
               || string.Equals(gate, "passed", StringComparison.OrdinalIgnoreCase)
               || string.Equals(gate, "accepted", StringComparison.OrdinalIgnoreCase)
               || string.Equals(gate, "success", StringComparison.OrdinalIgnoreCase);
    }
}
