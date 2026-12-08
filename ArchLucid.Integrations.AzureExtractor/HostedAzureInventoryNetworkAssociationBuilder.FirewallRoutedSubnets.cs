using System.Text.Json;

using ArchLucid.Core.AzureExtractor;

namespace ArchLucid.Integrations.AzureExtractor;

internal static partial class HostedAzureInventoryNetworkAssociationBuilder
{
    private static void AddFirewallRoutedSubnetAssociations(
        IReadOnlyList<HostedAzureArmResourceRecord> resources,
        List<HostedAzureArmNetworkAssociationRecord> rows,
        HashSet<string> keys)
    {
        List<(string FirewallResourceId, string PrivateIpAddress)> firewallPrivateIpFacts = [];
        List<(string RouteTableResourceId, string RoutesJson)> routeTableFacts = [];

        foreach (HostedAzureArmResourceRecord resource in resources)
        {
            if (resource.ResourceType.Contains("azureFirewalls", StringComparison.OrdinalIgnoreCase))
            {
                foreach (string privateIpAddress in ReadFirewallPrivateIpAddresses(resource))
                {
                    firewallPrivateIpFacts.Add((resource.ResourceId, privateIpAddress));
                }

                continue;
            }

            if (!resource.ResourceType.Contains("routeTables", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string? routesJson = TryReadProperty(resource.Properties, "routes");

            if (string.IsNullOrWhiteSpace(routesJson))
            {
                continue;
            }

            routeTableFacts.Add((resource.ResourceId, routesJson));
        }

        if (firewallPrivateIpFacts.Count is 0 || routeTableFacts.Count is 0)
        {
            return;
        }

        foreach ((string firewallResourceId, string privateIpAddress) in firewallPrivateIpFacts)
        {
            foreach ((string routeTableResourceId, string routesJson) in routeTableFacts)
            {
                List<HostedAzureArmNetworkAssociationRecord> subnetRows = rows
                    .Where(
                        row =>
                            row.AssociationType.Equals(
                                AzureInventoryRelationshipAssociationTypes.SubnetToRouteTable,
                                StringComparison.OrdinalIgnoreCase)
                            && row.ToResourceId.Equals(routeTableResourceId, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                foreach (HostedAzureArmNetworkAssociationRecord subnetRow in subnetRows)
                {
                    if (!RouteTableRoutesVirtualApplianceToIp(routesJson, privateIpAddress))
                    {
                        continue;
                    }

                    AddRow(
                        rows,
                        keys,
                        firewallResourceId,
                        subnetRow.FromResourceId,
                        AzureInventoryRelationshipAssociationTypes.FirewallToSubnet);
                }
            }
        }
    }

    private static IEnumerable<string> ReadFirewallPrivateIpAddresses(HostedAzureArmResourceRecord resource)
    {
        HashSet<string> addresses = new(StringComparer.OrdinalIgnoreCase);

        string? ipConfigurationsJson = TryReadProperty(resource.Properties, "ipConfigurations");

        if (!string.IsNullOrWhiteSpace(ipConfigurationsJson))
        {
            AddPrivateIpAddressesFromIpConfigurationsJson(ipConfigurationsJson, addresses);
        }

        string? managementIpConfigurationsJson =
            TryReadProperty(resource.Properties, "managementIpConfigurations");

        if (!string.IsNullOrWhiteSpace(managementIpConfigurationsJson))
        {
            AddPrivateIpAddressesFromIpConfigurationsJson(managementIpConfigurationsJson, addresses);
        }

        foreach (KeyValuePair<string, object?> property in resource.Properties)
        {
            if (!property.Key.StartsWith("ipConfiguration.privateIPAddress", StringComparison.OrdinalIgnoreCase)
                && !property.Key.StartsWith(
                    "managementIpConfiguration.privateIPAddress",
                    StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string? text = property.Value?.ToString();

            if (!string.IsNullOrWhiteSpace(text))
            {
                addresses.Add(text.Trim());
            }
        }

        return addresses;
    }

    private static void AddPrivateIpAddressesFromIpConfigurationsJson(
        string ipConfigurationsJson,
        HashSet<string> addresses)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(ipConfigurationsJson);

            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                return;
            }

            foreach (JsonElement ipConfiguration in document.RootElement.EnumerateArray())
            {
                string? privateIpAddress = TryReadPrivateIpAddressFromIpConfiguration(ipConfiguration);

                if (!string.IsNullOrWhiteSpace(privateIpAddress))
                {
                    addresses.Add(privateIpAddress.Trim());
                }
            }
        }
        catch (JsonException)
        {
        }
    }

    private static string? TryReadPrivateIpAddressFromIpConfiguration(JsonElement ipConfiguration)
    {
        if (ipConfiguration.TryGetProperty("properties", out JsonElement properties)
            && properties.ValueKind is JsonValueKind.Object
            && properties.TryGetProperty("privateIPAddress", out JsonElement nestedPrivateIp)
            && nestedPrivateIp.ValueKind is JsonValueKind.String)
        {
            return nestedPrivateIp.GetString();
        }

        if (ipConfiguration.TryGetProperty("privateIPAddress", out JsonElement privateIp)
            && privateIp.ValueKind is JsonValueKind.String)
        {
            return privateIp.GetString();
        }

        return null;
    }

    private static bool RouteTableRoutesVirtualApplianceToIp(string routesJson, string privateIpAddress)
    {
        if (string.IsNullOrWhiteSpace(privateIpAddress))
        {
            return false;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(routesJson);

            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                return false;
            }

            foreach (JsonElement route in document.RootElement.EnumerateArray())
            {
                if (!RouteElementTargetsVirtualApplianceIp(route, privateIpAddress))
                {
                    continue;
                }

                return true;
            }
        }
        catch (JsonException)
        {
        }

        return false;
    }

    private static bool RouteElementTargetsVirtualApplianceIp(JsonElement route, string privateIpAddress)
    {
        JsonElement properties = route;

        if (route.TryGetProperty("properties", out JsonElement nestedProperties)
            && nestedProperties.ValueKind is JsonValueKind.Object)
        {
            properties = nestedProperties;
        }

        if (!properties.TryGetProperty("nextHopType", out JsonElement nextHopTypeElement)
            || nextHopTypeElement.ValueKind is not JsonValueKind.String)
        {
            return false;
        }

        string nextHopType = nextHopTypeElement.GetString() ?? string.Empty;

        if (!nextHopType.Equals("VirtualAppliance", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (!properties.TryGetProperty("nextHopIpAddress", out JsonElement nextHopIpElement)
            || nextHopIpElement.ValueKind is not JsonValueKind.String)
        {
            return false;
        }

        string nextHopIpAddress = nextHopIpElement.GetString() ?? string.Empty;

        return nextHopIpAddress.Equals(privateIpAddress, StringComparison.OrdinalIgnoreCase);
    }
}