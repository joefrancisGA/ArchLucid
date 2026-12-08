using System.Text.Json;

namespace ArchLucid.Core.AzureExtractor;

/// <summary>Reads private-endpoint ARM ids from a <c>privateEndpointConnections</c> JSON array.</summary>
public static class AzureInventoryPrivateEndpointConnectionIdsReader
{
    public static IReadOnlyList<string> ReadPrivateEndpointArmIds(string? connectionsJson)
    {
        if (string.IsNullOrWhiteSpace(connectionsJson))
        {
            return [];
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(connectionsJson);
            JsonElement root = document.RootElement;

            if (root.ValueKind is not JsonValueKind.Array)
            {
                return [];
            }

            List<string> privateEndpointIds = [];

            foreach (JsonElement connection in root.EnumerateArray())
            {
                string? privateEndpointId = TryReadPrivateEndpointArmId(connection);

                if (!string.IsNullOrWhiteSpace(privateEndpointId))
                {
                    privateEndpointIds.Add(privateEndpointId);
                }
            }

            return privateEndpointIds;
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static string? TryReadPrivateEndpointArmId(JsonElement connection)
    {
        if (connection.TryGetProperty("properties", out JsonElement propertiesElement)
            && propertiesElement.ValueKind is JsonValueKind.Object
            && propertiesElement.TryGetProperty("privateEndpoint", out JsonElement privateEndpointElement))
        {
            string? fromNested = TryReadIdFromReferenceObject(privateEndpointElement);

            if (!string.IsNullOrWhiteSpace(fromNested))
            {
                return fromNested;
            }
        }

        if (connection.TryGetProperty("privateEndpoint", out JsonElement directPrivateEndpointElement))
        {
            return TryReadIdFromReferenceObject(directPrivateEndpointElement);
        }

        return null;
    }

    private static string? TryReadIdFromReferenceObject(JsonElement referenceElement)
    {
        if (referenceElement.ValueKind is JsonValueKind.String)
        {
            return referenceElement.GetString()?.Trim();
        }

        if (referenceElement.ValueKind is not JsonValueKind.Object)
        {
            return null;
        }

        if (referenceElement.TryGetProperty("id", out JsonElement idElement)
            && idElement.ValueKind is JsonValueKind.String)
        {
            return idElement.GetString()?.Trim();
        }

        return null;
    }
}