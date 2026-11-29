using System.Net;
using System.Text.Json;

using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Common;

namespace ArchLucid.Cli.Commands;

internal static class CitationIntegrityApiLoader
{
    internal static async Task<CitationIntegrityRunBundle?> TryLoadRunBundleAsync(
        HttpClient http,
        string runId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentException.ThrowIfNullOrWhiteSpace(runId);

        try
        {
            using HttpResponseMessage response = await http.GetAsync($"/v1/architecture/review/{runId}", cancellationToken);

            if (response.StatusCode != HttpStatusCode.OK)
                return null;

            string body = await response.Content.ReadAsStringAsync(cancellationToken);
            using JsonDocument doc = JsonDocument.Parse(body);
            JsonElement root = doc.RootElement;

            if (!root.TryGetProperty("run", out JsonElement run) || run.ValueKind != JsonValueKind.Object)
                return null;

            ArchitectureRunStatus status = ParseRunStatus(run);
            List<object> rawResults = [];

            if (root.TryGetProperty("results", out JsonElement results) && results.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement result in results.EnumerateArray())
                {
                    object? raw = JsonSerializer.Deserialize<object>(result.GetRawText());

                    if (raw is not null)
                        rawResults.Add(raw);
                }
            }

            return new CitationIntegrityRunBundle
            {
                RunId = runId,
                Status = status,
                AgentResults = CitationIntegrityAgentResultParser.Parse(rawResults),
            };
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            return null;
        }
    }

    private static ArchitectureRunStatus ParseRunStatus(JsonElement run)
    {
        if (!run.TryGetProperty("status", out JsonElement statusEl))
            throw new JsonException("Run status is missing.");

        if (statusEl.ValueKind == JsonValueKind.String)
        {
            string? statusRaw = statusEl.GetString();

            if (!string.IsNullOrWhiteSpace(statusRaw)
                && ArchLucid.Contracts.Serialization.DefinedEnum.TryParse(statusRaw, ignoreCase: true, out ArchitectureRunStatus parsed))
            {
                return parsed;
            }

            throw new JsonException("Run status is undefined.");
        }

        if (statusEl.ValueKind == JsonValueKind.Number && statusEl.TryGetInt32(out int numericStatus)
            && global::ArchLucid.Contracts.Serialization.DefinedEnum.TryParse(numericStatus.ToString(global::System.Globalization.CultureInfo.InvariantCulture), ignoreCase: false, out ArchitectureRunStatus ordinalValue))
            return ordinalValue;

        throw new JsonException("Run status is undefined.");
    }
}

