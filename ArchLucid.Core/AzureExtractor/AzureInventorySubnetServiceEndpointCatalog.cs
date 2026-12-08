namespace ArchLucid.Core.AzureExtractor;

/// <summary>
///     Maps subnet <c>serviceEndpoints[].service</c> values to inventory ARM resource types for service-endpoint edges.
/// </summary>
public static class AzureInventorySubnetServiceEndpointCatalog
{
    public static bool TryResolveArmResourceType(string? serviceName, out string resourceType)
    {
        resourceType = string.Empty;

        if (string.IsNullOrWhiteSpace(serviceName))
        {
            return false;
        }

        string normalized = serviceName.Trim();

        foreach (KeyValuePair<string, string> entry in ServiceToResourceType)
        {
            if (normalized.Equals(entry.Key, StringComparison.OrdinalIgnoreCase))
            {
                resourceType = entry.Value;
                return true;
            }
        }

        return false;
    }

    private static readonly Dictionary<string, string> ServiceToResourceType =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["Microsoft.Storage"] = "Microsoft.Storage/storageAccounts",
            ["Microsoft.Sql"] = "Microsoft.Sql/servers",
            ["Microsoft.KeyVault"] = "Microsoft.KeyVault/vaults",
            ["Microsoft.CognitiveServices"] = "Microsoft.CognitiveServices/accounts",
            ["Microsoft.ServiceBus"] = "Microsoft.ServiceBus/namespaces",
            ["Microsoft.EventHub"] = "Microsoft.EventHub/namespaces",
        };
}