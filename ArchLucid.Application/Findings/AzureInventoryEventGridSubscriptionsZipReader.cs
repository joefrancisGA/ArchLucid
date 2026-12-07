using System.Text.Json;

using ArchLucid.Core.AzureExtractor;

namespace ArchLucid.Application.Findings;

internal static class AzureInventoryEventGridSubscriptionsZipReader
{
    public static (bool FilePresent, IReadOnlyList<AzureInventoryEventGridSubscriptionRow> Rows) TryRead(byte[] packageBytes)
    {
        string? json = AzureInventoryZipJsonEntryReader.TryReadEntry(
            packageBytes,
            AzureExtractorPackageZipEntryNames.EventGridSubscriptions);

        if (json is null)
            return (false, []);

        try
        {
            using JsonDocument document = JsonDocument.Parse(json);

            if (document.RootElement.ValueKind != JsonValueKind.Array)
                return (true, []);

            List<AzureInventoryEventGridSubscriptionRow> rows = [];

            foreach (JsonElement element in document.RootElement.EnumerateArray())
            {
                if (AzureInventoryEventGridSubscriptionParser.TryParse(element, out AzureInventoryEventGridSubscriptionRow? row, out _)
                    && row is not null)
                    rows.Add(row);
            }

            return (true, rows);
        }
        catch (JsonException)
        {
            return (true, []);
        }
    }
}