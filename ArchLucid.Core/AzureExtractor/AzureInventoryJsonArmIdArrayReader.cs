using System.Text.Json;

namespace ArchLucid.Core.AzureExtractor;

/// <summary>Reads ARM resource ids from JSON arrays of objects with an <c>id</c> property.</summary>
public static class AzureInventoryJsonArmIdArrayReader
{
    public static IEnumerable<string> ReadArmIds(string? jsonArray)
    {
        foreach (string armId in ParseArmIds(jsonArray))
        {
            yield return armId;
        }
    }

    private static IReadOnlyList<string> ParseArmIds(string? jsonArray)
    {
        if (string.IsNullOrWhiteSpace(jsonArray))
        {
            return [];
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(jsonArray);

            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                return [];
            }

            List<string> armIds = [];

            foreach (JsonElement element in document.RootElement.EnumerateArray())
            {
                string? armId = TryReadArmId(element);

                if (!string.IsNullOrWhiteSpace(armId))
                {
                    armIds.Add(armId.Trim());
                }
            }

            return armIds;
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static string? TryReadArmId(JsonElement element)
    {
        if (element.ValueKind is JsonValueKind.String)
        {
            return element.GetString();
        }

        if (element.ValueKind is not JsonValueKind.Object)
        {
            return null;
        }

        if (element.TryGetProperty("id", out JsonElement idElement) && idElement.ValueKind is JsonValueKind.String)
        {
            return idElement.GetString();
        }

        return null;
    }
}