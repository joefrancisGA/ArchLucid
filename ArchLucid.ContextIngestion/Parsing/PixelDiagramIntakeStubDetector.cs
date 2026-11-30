using System.Text.Json;

using ArchLucid.Contracts.Persistence.Context;

namespace ArchLucid.ContextIngestion.Parsing;

/// <summary>
///     Detects AS-004 pixel diagram intake stubs in structured diagram JSON documents.
/// </summary>
public static class PixelDiagramIntakeStubDetector
{
    private const string PixelStubKind = "pixel-diagram-not-verifiable";

    public static bool TryDetect(
        ContextDocumentReference document,
        out PixelDiagramIntakeStubMetadata metadata)
    {
        ArgumentNullException.ThrowIfNull(document);
        metadata = default!;

        if (!SupportedContextDocumentContentTypes.IsStructuredDiagramJsonContentType(document.ContentType))
            return false;

        string content = document.Content;
        if (string.IsNullOrWhiteSpace(content))
        {
            return false;
        }

        if (content[0] == '\uFEFF')
            content = content[1..];

        try
        {
            using JsonDocument json = JsonDocument.Parse(content);
            JsonElement root = json.RootElement;

            if (root.ValueKind is not JsonValueKind.Object)
            {
                return false;
            }

            if (!root.TryGetProperty("intakeStub", out JsonElement intakeStub)
                || intakeStub.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            if (!string.Equals(ReadString(intakeStub, "kind"), PixelStubKind, StringComparison.Ordinal))
            {
                return false;
            }

            metadata = new PixelDiagramIntakeStubMetadata(
                document.Name,
                ReadString(intakeStub, "sourceMimeType") ?? string.Empty,
                ReadString(intakeStub, "evidenceItemId"),
                ReadString(intakeStub, "pendingStoredFileMarker"));

            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static string? ReadString(JsonElement obj, string propertyName) =>
        obj.TryGetProperty(propertyName, out JsonElement value)
        && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}
