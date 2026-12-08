using System.Text.Json;

using ArchLucid.Core.AzureExtractor;

namespace ArchLucid.Integrations.AzureExtractor;

/// <summary>
///     Links subnets with service endpoints to data-plane resources in the same resource group (IE-RF-01).
/// </summary>
internal static class HostedAzureInventorySubnetServiceEndpointAssociationBuilder
{
    public static IReadOnlyList<HostedAzureArmNetworkAssociationRecord> Build(
        IReadOnlyList<HostedAzureArmResourceRecord> resources)
    {
        ArgumentNullException.ThrowIfNull(resources);

        Dictionary<string, HashSet<string>> servicesBySubnetId = BuildServicesBySubnetId(resources);
        Dictionary<string, List<string>> dataResourcesByResourceGroupScope =
            BuildDataResourcesByResourceGroupScope(resources);

        List<HostedAzureArmNetworkAssociationRecord> rows = [];
        HashSet<string> keys = new(StringComparer.OrdinalIgnoreCase);

        foreach (KeyValuePair<string, HashSet<string>> entry in servicesBySubnetId)
        {
            string subnetId = entry.Key;
            string? resourceGroupScope = TryReadResourceGroupScope(subnetId);

            if (string.IsNullOrWhiteSpace(resourceGroupScope)
                || !dataResourcesByResourceGroupScope.TryGetValue(resourceGroupScope, out List<string>? candidates))
            {
                continue;
            }

            foreach (string serviceName in entry.Value)
            {
                if (!AzureInventorySubnetServiceEndpointCatalog.TryResolveArmResourceType(serviceName, out string armType))
                {
                    continue;
                }

                foreach (string targetId in candidates.Where(id => ResourceTypeMatches(id, armType)))
                {
                    AddRow(rows, keys, subnetId, targetId);
                }
            }
        }

        return rows;
    }

    private static Dictionary<string, HashSet<string>> BuildServicesBySubnetId(
        IReadOnlyList<HostedAzureArmResourceRecord> resources)
    {
        Dictionary<string, HashSet<string>> servicesBySubnetId = new(StringComparer.OrdinalIgnoreCase);

        foreach (HostedAzureArmResourceRecord resource in resources)
        {
            if (!resource.ResourceType.EndsWith("/virtualNetworks", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!TryReadJsonArrayProperty(resource.Properties, "subnets", out JsonElement subnets))
            {
                continue;
            }

            foreach (JsonElement subnet in subnets.EnumerateArray())
            {
                string? subnetId = TryReadSubnetId(subnet);

                if (string.IsNullOrWhiteSpace(subnetId))
                {
                    continue;
                }

                if (!TryReadServiceEndpoints(subnet, out JsonElement serviceEndpoints))
                {
                    continue;
                }

                HashSet<string> services = servicesBySubnetId.GetValueOrDefault(subnetId)
                    ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (JsonElement endpoint in serviceEndpoints.EnumerateArray())
                {
                    if (endpoint.ValueKind is not JsonValueKind.Object
                        || !endpoint.TryGetProperty("service", out JsonElement serviceElement)
                        || serviceElement.ValueKind is not JsonValueKind.String)
                    {
                        continue;
                    }

                    string? service = serviceElement.GetString();

                    if (!string.IsNullOrWhiteSpace(service))
                    {
                        services.Add(service.Trim());
                    }
                }

                if (services.Count > 0)
                {
                    servicesBySubnetId[subnetId] = services;
                }
            }
        }

        return servicesBySubnetId;
    }

    private static Dictionary<string, List<string>> BuildDataResourcesByResourceGroupScope(
        IReadOnlyList<HostedAzureArmResourceRecord> resources)
    {
        Dictionary<string, List<string>> byScope = new(StringComparer.OrdinalIgnoreCase);

        foreach (HostedAzureArmResourceRecord resource in resources)
        {
            string? scope = TryReadResourceGroupScope(resource.ResourceId);

            if (string.IsNullOrWhiteSpace(scope))
            {
                continue;
            }

            if (!IsDataPlaneResourceType(resource.ResourceType))
            {
                continue;
            }

            if (!byScope.TryGetValue(scope, out List<string>? ids))
            {
                ids = [];
                byScope[scope] = ids;
            }

            ids.Add(resource.ResourceId);
        }

        return byScope;
    }

    private static bool IsDataPlaneResourceType(string resourceType)
    {
        return resourceType.Equals("Microsoft.Storage/storageAccounts", StringComparison.OrdinalIgnoreCase)
            || resourceType.Equals("Microsoft.Sql/servers", StringComparison.OrdinalIgnoreCase)
            || resourceType.Equals("Microsoft.KeyVault/vaults", StringComparison.OrdinalIgnoreCase)
            || resourceType.Equals("Microsoft.CognitiveServices/accounts", StringComparison.OrdinalIgnoreCase)
            || resourceType.Equals("Microsoft.ServiceBus/namespaces", StringComparison.OrdinalIgnoreCase)
            || resourceType.Equals("Microsoft.EventHub/namespaces", StringComparison.OrdinalIgnoreCase);
    }

    private static bool ResourceTypeMatches(string resourceId, string armResourceType)
    {
        return resourceId.Contains(
            $"/providers/{armResourceType}/",
            StringComparison.OrdinalIgnoreCase);
    }

    private static void AddRow(
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys,
        string fromResourceId,
        string toResourceId)
    {
        string key = $"{fromResourceId}|{toResourceId}|{AzureInventoryRelationshipAssociationTypes.SubnetServiceEndpoint}";

        if (!keys.Add(key))
        {
            return;
        }

        rows.Add(
            new HostedAzureArmNetworkAssociationRecord(
                FromResourceId: fromResourceId,
                ToResourceId: toResourceId,
                AssociationType: AzureInventoryRelationshipAssociationTypes.SubnetServiceEndpoint));
    }

    private static bool TryReadJsonArrayProperty(
        IReadOnlyDictionary<string, object?> properties,
        string propertyName,
        out JsonElement array)
    {
        array = default;

        if (!properties.TryGetValue(propertyName, out object? raw)
            || raw is not string json
            || string.IsNullOrWhiteSpace(json))
        {
            return false;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            array = document.RootElement.Clone();

            return array.ValueKind is JsonValueKind.Array;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static string? TryReadSubnetId(JsonElement subnet)
    {
        if (subnet.TryGetProperty("id", out JsonElement idElement)
            && idElement.ValueKind is JsonValueKind.String)
        {
            return idElement.GetString();
        }

        return null;
    }

    private static bool TryReadServiceEndpoints(JsonElement subnet, out JsonElement serviceEndpoints)
    {
        serviceEndpoints = default;

        if (subnet.TryGetProperty("serviceEndpoints", out JsonElement direct)
            && direct.ValueKind is JsonValueKind.Array)
        {
            serviceEndpoints = direct;
            return true;
        }

        if (subnet.TryGetProperty("properties", out JsonElement properties)
            && properties.ValueKind is JsonValueKind.Object
            && properties.TryGetProperty("serviceEndpoints", out JsonElement nested)
            && nested.ValueKind is JsonValueKind.Array)
        {
            serviceEndpoints = nested;
            return true;
        }

        return false;
    }

    private static string? TryReadResourceGroupScope(string resourceId)
    {
        const string marker = "/resourceGroups/";

        int start = resourceId.IndexOf(marker, StringComparison.OrdinalIgnoreCase);

        if (start < 0)
        {
            return null;
        }

        start += marker.Length;
        int end = resourceId.IndexOf('/', start);

        if (end < 0)
        {
            return null;
        }

        return resourceId[..end];
    }
}