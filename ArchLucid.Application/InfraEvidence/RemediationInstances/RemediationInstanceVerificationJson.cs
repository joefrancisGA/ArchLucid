using System.Text.Json;

namespace ArchLucid.Application.InfraEvidence.RemediationInstances;

internal static class RemediationInstanceVerificationJson
{
    internal static bool TryReadVerificationPassed(string? payload, Guid expectedSnapshotId)
    {
        if (payload is not { Length: > 0 and <= 16384 }
            || expectedSnapshotId == Guid.Empty)
        {
            return false;
        }

        try
        {
            using JsonDocument json = JsonDocument.Parse(payload);
            JsonElement root = json.RootElement;

            return root.ValueKind == JsonValueKind.Object
                && root.TryGetProperty("passed", out JsonElement passed)
                && passed.ValueKind == JsonValueKind.True
                && root.TryGetProperty("verificationSnapshotId", out JsonElement pin)
                && pin.ValueKind == JsonValueKind.String
                && pin.TryGetGuid(out Guid id)
                && id == expectedSnapshotId;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}