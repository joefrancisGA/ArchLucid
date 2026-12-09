using System.Text.Json;

namespace ArchLucid.Integrations.AzureExtractor;

/// <summary>
///     Type-specific list-page truncation signals for forensic Reader GET (inventory FND-194).
/// </summary>
internal static class HostedAzureArmListDocumentTypeTruncationHeuristics
{
    public static bool SuggestsTruncatedListPayload(string? resourceType, JsonElement resourceRoot)
    {
        if (string.IsNullOrWhiteSpace(resourceType))
        {
            return false;
        }

        if (!resourceRoot.TryGetProperty("properties", out JsonElement propertiesElement)
            || propertiesElement.ValueKind is not JsonValueKind.Object)
        {
            return false;
        }

        string normalizedType = resourceType.Trim();

        if (normalizedType.Contains("Microsoft.Network/routeTables", StringComparison.OrdinalIgnoreCase))
        {
            return RouteTableListPayloadLooksTruncated(propertiesElement);
        }

        if (normalizedType.Contains("Microsoft.Network/virtualNetworks", StringComparison.OrdinalIgnoreCase))
        {
            return VirtualNetworkListPayloadLooksTruncated(propertiesElement);
        }

        if (normalizedType.Contains("Microsoft.Network/privateEndpoints", StringComparison.OrdinalIgnoreCase))
        {
            return PrivateEndpointListPayloadLooksTruncated(propertiesElement);
        }

        if (normalizedType.Contains("Microsoft.Sql/servers", StringComparison.OrdinalIgnoreCase)
            && !normalizedType.Contains("/databases", StringComparison.OrdinalIgnoreCase))
        {
            return SqlServerListPayloadLooksTruncated(propertiesElement);
        }

        return false;
    }

    private static bool RouteTableListPayloadLooksTruncated(JsonElement propertiesElement)
    {
        if (!propertiesElement.TryGetProperty("routes", out JsonElement routesElement)
            || routesElement.ValueKind is not JsonValueKind.Array
            || routesElement.GetArrayLength() is 0)
        {
            return false;
        }

        foreach (JsonElement routeElement in routesElement.EnumerateArray())
        {
            if (!routeElement.TryGetProperty("properties", out JsonElement routeProperties)
                || routeProperties.ValueKind is not JsonValueKind.Object)
            {
                return true;
            }

            if (!routeProperties.TryGetProperty("nextHopType", out JsonElement nextHopTypeElement)
                || nextHopTypeElement.ValueKind is not JsonValueKind.String
                || string.IsNullOrWhiteSpace(nextHopTypeElement.GetString()))
            {
                return true;
            }

            string nextHopType = nextHopTypeElement.GetString()!;

            if (nextHopType.Equals("VirtualAppliance", StringComparison.OrdinalIgnoreCase)
                && !TryReadNonEmptyString(routeProperties, "nextHopIpAddress"))
            {
                return true;
            }
        }

        return false;
    }

    private static bool VirtualNetworkListPayloadLooksTruncated(JsonElement propertiesElement)
    {
        if (!propertiesElement.TryGetProperty("subnets", out JsonElement subnetsElement)
            || subnetsElement.ValueKind is not JsonValueKind.Array
            || subnetsElement.GetArrayLength() is 0)
        {
            return false;
        }

        foreach (JsonElement subnetElement in subnetsElement.EnumerateArray())
        {
            if (!subnetElement.TryGetProperty("properties", out JsonElement subnetProperties)
                || subnetProperties.ValueKind is not JsonValueKind.Object)
            {
                return true;
            }

            if (TryReadNonEmptyString(subnetProperties, "addressPrefix"))
            {
                continue;
            }

            if (subnetProperties.TryGetProperty("addressPrefixes", out JsonElement prefixesElement)
                && prefixesElement.ValueKind is JsonValueKind.Array
                && prefixesElement.GetArrayLength() > 0)
            {
                continue;
            }

            if (subnetProperties.TryGetProperty("delegations", out JsonElement delegationsElement)
                && delegationsElement.ValueKind is JsonValueKind.Array
                && delegationsElement.GetArrayLength() > 0)
            {
                continue;
            }

            if (subnetProperties.TryGetProperty("serviceEndpoints", out JsonElement endpointsElement)
                && endpointsElement.ValueKind is JsonValueKind.Array
                && endpointsElement.GetArrayLength() > 0)
            {
                continue;
            }

            return true;
        }

        return false;
    }

    private static bool PrivateEndpointListPayloadLooksTruncated(JsonElement propertiesElement)
    {
        if (TryReadNonEmptyString(propertiesElement, "subnet.id"))
        {
            return false;
        }

        if (propertiesElement.TryGetProperty("subnet", out JsonElement subnetElement)
            && subnetElement.ValueKind is JsonValueKind.Object
            && TryReadNonEmptyString(subnetElement, "id"))
        {
            return false;
        }

        if (propertiesElement.TryGetProperty("privateLinkServiceConnections", out JsonElement connectionsElement)
            && connectionsElement.ValueKind is JsonValueKind.Array
            && connectionsElement.GetArrayLength() > 0)
        {
            return PrivateLinkConnectionsLookTruncated(connectionsElement);
        }

        if (propertiesElement.TryGetProperty("manualPrivateLinkServiceConnections", out JsonElement manualConnectionsElement)
            && manualConnectionsElement.ValueKind is JsonValueKind.Array
            && manualConnectionsElement.GetArrayLength() > 0)
        {
            return PrivateLinkConnectionsLookTruncated(manualConnectionsElement);
        }

        if (TryReadNonEmptyString(propertiesElement, "privateLinkServiceId"))
        {
            return false;
        }

        return true;
    }

    private static bool PrivateLinkConnectionsLookTruncated(JsonElement connectionsElement)
    {
        foreach (JsonElement connectionElement in connectionsElement.EnumerateArray())
        {
            if (!connectionElement.TryGetProperty("properties", out JsonElement connectionProperties)
                || connectionProperties.ValueKind is not JsonValueKind.Object)
            {
                return true;
            }

            if (!connectionProperties.TryGetProperty("privateLinkServiceId", out JsonElement serviceIdElement)
                || serviceIdElement.ValueKind is not JsonValueKind.String
                || string.IsNullOrWhiteSpace(serviceIdElement.GetString()))
            {
                return true;
            }
        }

        return false;
    }

    private static bool SqlServerListPayloadLooksTruncated(JsonElement propertiesElement)
    {
        if (!propertiesElement.TryGetProperty("virtualNetworkRules", out JsonElement rulesElement)
            || rulesElement.ValueKind is not JsonValueKind.Array
            || rulesElement.GetArrayLength() is 0)
        {
            return false;
        }

        foreach (JsonElement ruleElement in rulesElement.EnumerateArray())
        {
            if (!ruleElement.TryGetProperty("properties", out JsonElement ruleProperties)
                || ruleProperties.ValueKind is not JsonValueKind.Object)
            {
                return true;
            }

            if (!TryReadNonEmptyString(ruleProperties, "virtualNetworkSubnetId"))
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryReadNonEmptyString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out JsonElement valueElement)
            || valueElement.ValueKind is not JsonValueKind.String)
        {
            return false;
        }

        return !string.IsNullOrWhiteSpace(valueElement.GetString());
    }
}