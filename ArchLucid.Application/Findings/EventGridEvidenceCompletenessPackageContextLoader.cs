using System.Text.Json;

using ArchLucid.Application.InfraEvidence;
using ArchLucid.Core.AzureExtractor;
using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.Findings;

internal static class EventGridEvidenceCompletenessPackageContextLoader
{
    public static EventGridEvidenceCompletenessPackageContext Load(byte[]? packageBytes)
    {
        if (packageBytes is null || packageBytes.Length == 0)
            return EventGridEvidenceCompletenessPackageContext.Empty;

        (bool filePresent, IReadOnlyList<AzureInventoryEventGridSubscriptionRow> rows) =
            AzureInventoryEventGridSubscriptionsZipReader.TryRead(packageBytes);

        return new(
            filePresent,
            rows,
            TryReadPackagePublisherEnumerationDenied(packageBytes));
    }

    private static bool TryReadPackagePublisherEnumerationDenied(byte[] packageBytes)
    {
        string? manifestJson = AzureInventoryZipJsonEntryReader.TryReadEntry(
            packageBytes,
            AzureExtractorPackageZipEntryNames.Manifest);

        if (string.IsNullOrWhiteSpace(manifestJson))
            return false;

        try
        {
            using JsonDocument document = JsonDocument.Parse(manifestJson);

            if (!document.RootElement.TryGetProperty("warnings", out JsonElement warnings)
                || warnings.ValueKind != JsonValueKind.Array)
                return false;

            foreach (JsonElement warning in warnings.EnumerateArray())
            {
                if (warning.ValueKind != JsonValueKind.String)
                    continue;

                string? code = warning.GetString();

                if (code is not null
                    && code.Equals(
                        AzureInventoryPaasChildCompletenessWarningCodes.PartialChildEnumeration,
                        StringComparison.OrdinalIgnoreCase))
                    return true;
            }
        }
        catch (JsonException)
        {
            return false;
        }

        return false;
    }
}