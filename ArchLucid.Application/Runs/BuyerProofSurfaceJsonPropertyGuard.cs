using System.Text.Json;

using ArchLucid.Contracts.Runs;

namespace ArchLucid.Application.Runs;

/// <summary>
///     TB-283 / TB-285 wire-safety check for buyer proof JSON — keep forbidden names aligned with
///     <c>ProofSurfaceContractRegistry</c> (Api contract drift tests).
/// </summary>
public static class BuyerProofSurfaceJsonPropertyGuard
{
    /// <summary>Forbidden property names anywhere in buyer-summary JSON (camelCase wire names).</summary>
    public static readonly string[] ForbiddenWirePropertyNames =
    [
        "contextSnapshot",
        "graphSnapshot",
        "findingsSnapshot",
        "goldenManifest",
        "artifactBundle",
        "decisionTrace",
        "results",
        "engineProvenance",
        "contextSnapshotId",
        "graphSnapshotId",
        "findingsSnapshotId",
        "decisionTraceId",
        "traceId",
        "rawResponse",
        "systemPrompt",
        "userPrompt",
        "parsedResultJson",
        "fullSystemPromptInline",
        "fullUserPromptInline",
        "fullResponseInline",
        "fullSystemPromptBlobKey",
        "fullUserPromptBlobKey",
        "fullResponseBlobKey",
        "payload",
        "payloadJson",
        "rationale",
    ];

    private static readonly HashSet<string> ForbiddenSet = new(ForbiddenWirePropertyNames, StringComparer.Ordinal);

    public static IReadOnlyList<string> CollectForbiddenWireProperties(JsonElement element)
    {
        List<string> hits = [];

        CollectForbiddenWirePropertiesCore(element, hits);

        return hits;
    }

    public static void AssertBuyerSummaryWireSafe(BuyerRunDetailSummaryDto summary, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(summary);
        ArgumentNullException.ThrowIfNull(options);

        byte[] utf8 = JsonSerializer.SerializeToUtf8Bytes(summary, options);
        using JsonDocument document = JsonDocument.Parse(utf8);
        IReadOnlyList<string> hits = CollectForbiddenWireProperties(document.RootElement);

        if (hits.Count > 0)
        {
            throw new InvalidOperationException(
                $"Buyer summary JSON must not expose forbidden proof-surface properties: {string.Join(", ", hits.Distinct(StringComparer.Ordinal))}.");
        }
    }

    private static void CollectForbiddenWirePropertiesCore(JsonElement element, List<string> hits)
    {
        if (element.ValueKind is JsonValueKind.Object)
        {
            foreach (JsonProperty property in element.EnumerateObject())
            {
                if (ForbiddenSet.Contains(property.Name))
                    hits.Add(property.Name);

                CollectForbiddenWirePropertiesCore(property.Value, hits);
            }

            return;
        }

        if (element.ValueKind is JsonValueKind.Array)
        {
            foreach (JsonElement child in element.EnumerateArray())
                CollectForbiddenWirePropertiesCore(child, hits);
        }
    }
}