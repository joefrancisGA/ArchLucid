using System.Text.Json;

using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Core.AzureExtractor;

/// <summary>Resolves stored load balancer and application gateway backend targets (NR-25).</summary>
public static class AzureInventoryLoadBalancerBackendTrafficResolver
{
    public sealed record BackendTarget(string TargetArmId, int? RulePort)
    {
        /// <summary>Other configured ports on the same pool, in ascending order.</summary>
        public IReadOnlyList<int> AdditionalRulePorts { get; init; } = [];
    }

    public static IReadOnlyList<BackendTarget> ResolveLoadBalancerBackends(GraphNode loadBalancerNode)
    {
        ArgumentNullException.ThrowIfNull(loadBalancerNode);

        Dictionary<string, SortedSet<int>> portsByPoolId = BuildLoadBalancerPortsByPoolId(loadBalancerNode.Properties);

        if (!loadBalancerNode.Properties.TryGetValue("backendAddressPools", out string? poolsJson)
            || string.IsNullOrWhiteSpace(poolsJson))
        {
            return [];
        }

        return ParseLoadBalancerBackendTargets(poolsJson, portsByPoolId);
    }

    private static List<BackendTarget> ParseLoadBalancerBackendTargets(
        string poolsJson,
        IReadOnlyDictionary<string, SortedSet<int>> portsByPoolId)
    {
        List<BackendTarget> targets = [];

        try
        {
            using JsonDocument document = JsonDocument.Parse(poolsJson);
            JsonElement poolsRoot = document.RootElement;

            if (poolsRoot.ValueKind is JsonValueKind.String)
            {
                string? nestedPoolsJson = poolsRoot.GetString();

                if (string.IsNullOrWhiteSpace(nestedPoolsJson))
                {
                    return targets;
                }

                return ParseLoadBalancerBackendTargets(nestedPoolsJson, portsByPoolId);
            }

            if (!AzureExtractorJsonArrayRoot.TryCloneRows(poolsRoot, out JsonElement[] pools))
            {
                return targets;
            }

            foreach (JsonElement pool in pools)
            {
                string? poolId = TryReadPoolId(pool);
                SortedSet<int>? ports = null;

                if (!string.IsNullOrWhiteSpace(poolId))
                {
                    portsByPoolId.TryGetValue(ArmResourceIdNormalizer.Normalize(poolId), out ports);
                }

                int? rulePort = ports is { Count: > 0 } ? ports.Min : null;
                IReadOnlyList<int> additionalPorts = ports is { Count: > 1 }
                    ? Array.AsReadOnly(ports.Skip(1).ToArray())
                    : [];

                if (!TryGetBackendAddressPoolPropertiesBag(pool, out JsonElement properties))
                {
                    continue;
                }

                AddIpConfigurationTargets(targets, properties, "backendIPConfigurations", rulePort, nestedAddress: false, additionalPorts);
                AddIpConfigurationTargets(targets, properties, "loadBalancerBackendAddresses", rulePort, nestedAddress: true, additionalPorts);
            }
        }
        catch (JsonException)
        {
            return targets;
        }

        return targets;
    }

    public static IReadOnlyList<BackendTarget> ResolveApplicationGatewayBackends(GraphNode applicationGatewayNode)
    {
        ArgumentNullException.ThrowIfNull(applicationGatewayNode);

        if (!applicationGatewayNode.Properties.TryGetValue("backendAddressPools", out string? poolsJson)
            || string.IsNullOrWhiteSpace(poolsJson))
        {
            return [];
        }

        return ParseApplicationGatewayBackendTargets(poolsJson);
    }

    private static List<BackendTarget> ParseApplicationGatewayBackendTargets(string poolsJson)
    {
        List<BackendTarget> targets = [];

        try
        {
            using JsonDocument document = JsonDocument.Parse(poolsJson);
            JsonElement poolsRoot = document.RootElement;

            if (poolsRoot.ValueKind is JsonValueKind.String)
            {
                string? nestedPoolsJson = poolsRoot.GetString();

                if (string.IsNullOrWhiteSpace(nestedPoolsJson))
                {
                    return targets;
                }

                return ParseApplicationGatewayBackendTargets(nestedPoolsJson);
            }

            if (!AzureExtractorJsonArrayRoot.TryCloneRows(poolsRoot, out JsonElement[] pools))
            {
                return targets;
            }

            foreach (JsonElement pool in pools)
            {
                if (!TryGetBackendAddressPoolPropertiesBag(pool, out JsonElement properties))
                {
                    continue;
                }

                if (TryGetPropertyIgnoreCase(properties, "backendAddresses", out JsonElement addresses)
                    && addresses.ValueKind is JsonValueKind.Array)
                {
                    foreach (JsonElement address in addresses.EnumerateArray())
                    {
                        string? backendArmId = AzureInventoryApplicationGatewayBackendAddressReader.TryReadBackendResourceArmId(address);

                        if (string.IsNullOrWhiteSpace(backendArmId))
                        {
                            continue;
                        }

                        targets.Add(new BackendTarget(ArmResourceIdNormalizer.Normalize(backendArmId), null));
                    }
                }

                // NIC members sit on backendIPConfigurations. backendAddresses is the IP or FQDN list.
                AddIpConfigurationTargets(targets, properties, "backendIPConfigurations", rulePort: null, nestedAddress: false);
            }
        }
        catch (JsonException)
        {
            return targets;
        }

        return targets;
    }

    private static Dictionary<string, SortedSet<int>> BuildLoadBalancerPortsByPoolId(IReadOnlyDictionary<string, string> properties)
    {
        Dictionary<string, SortedSet<int>> portsByPoolId = new(StringComparer.OrdinalIgnoreCase);

        if (!properties.TryGetValue("loadBalancingRules", out string? rulesJson)
            || string.IsNullOrWhiteSpace(rulesJson))
        {
            return portsByPoolId;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(rulesJson);
            JsonElement rulesRoot = document.RootElement;

            if (rulesRoot.ValueKind is JsonValueKind.String)
            {
                string? nestedRulesJson = rulesRoot.GetString();

                if (string.IsNullOrWhiteSpace(nestedRulesJson))
                {
                    return portsByPoolId;
                }

                return BuildLoadBalancerPortsByPoolId(
                    new Dictionary<string, string>(StringComparer.Ordinal)
                    {
                        ["loadBalancingRules"] = nestedRulesJson,
                    });
            }

            if (!AzureExtractorJsonArrayRoot.TryCloneRows(rulesRoot, out JsonElement[] rules))
            {
                return portsByPoolId;
            }

            foreach (JsonElement rule in rules)
            {
                if (!AzureExtractorJsonObjectElement.TryUnwrapObject(rule, out JsonElement ruleElement))
                {
                    continue;
                }

                if (!TryGetLoadBalancingRulePropertiesBag(ruleElement, out JsonElement ruleProperties))
                {
                    continue;
                }

                if (!TryGetPropertyIgnoreCase(ruleProperties, "backendAddressPool", out JsonElement poolReference))
                {
                    continue;
                }

                string? poolId = TryReadBackendPoolReferenceId(poolReference);

                if (string.IsNullOrWhiteSpace(poolId))
                {
                    continue;
                }

                if (TryReadBackendPort(ruleProperties) is not int port)
                    continue;

                string normalizedPoolId = ArmResourceIdNormalizer.Normalize(poolId);
                if (!portsByPoolId.TryGetValue(normalizedPoolId, out SortedSet<int>? ports))
                {
                    ports = [];
                    portsByPoolId.Add(normalizedPoolId, ports);
                }

                ports.Add(port);
            }
        }
        catch (JsonException)
        {
            return portsByPoolId;
        }

        return portsByPoolId;
    }

    /// <summary>
    /// NIC pools list ip configuration ids directly. Standard IP-based pools nest the same id under
    /// <c>loadBalancerBackendAddresses[].properties.networkInterfaceIPConfiguration</c>.
    /// </summary>
    private static void AddIpConfigurationTargets(
        List<BackendTarget> targets,
        JsonElement poolProperties,
        string collectionName,
        int? rulePort,
        bool nestedAddress,
        IReadOnlyList<int>? additionalPorts = null)
    {
        if (!TryGetPropertyIgnoreCase(poolProperties, collectionName, out JsonElement configurations)
            || configurations.ValueKind is not JsonValueKind.Array)
        {
            return;
        }

        foreach (JsonElement configuration in configurations.EnumerateArray())
        {

            if (!AzureExtractorJsonObjectElement.TryResolveCollectionElement(configuration, nestedAddress, out JsonElement configurationElement))
            {
                continue;
            }

            string? ipConfigurationId = nestedAddress
                ? TryReadNestedNetworkInterfaceIpConfigurationId(configurationElement)
                : TryReadDirectId(configurationElement);

            if (string.IsNullOrWhiteSpace(ipConfigurationId))
            {
                continue;
            }

            string? backendArmId = AzureInventoryPublicIpConfigurationParentResolver.TryResolveParentArmId(
                ipConfigurationId);

            if (string.IsNullOrWhiteSpace(backendArmId))
            {
                continue;
            }

            targets.Add(new BackendTarget(ArmResourceIdNormalizer.Normalize(backendArmId), rulePort)
            {
                AdditionalRulePorts = additionalPorts ?? [],
            });
        }
    }

    private static string? TryReadDirectId(JsonElement configuration)
    {
        return AzureInventoryNetworkInterfaceIpConfigurationReferenceReader.TryReadArmId(configuration);
    }

    private static string? TryReadNestedNetworkInterfaceIpConfigurationId(JsonElement address)
    {

        if (address.ValueKind is JsonValueKind.String)
        {
            return TryReadNetworkInterfaceIpConfigurationReference(address);
        }

        if (TryGetPropertyIgnoreCase(address, "properties", out JsonElement properties)
            && properties.ValueKind is JsonValueKind.Object
            && TryGetPropertyIgnoreCase(properties, "networkInterfaceIPConfiguration", out JsonElement nestedReference))
        {
            return TryReadNetworkInterfaceIpConfigurationReference(nestedReference);
        }

        if (TryGetPropertyIgnoreCase(address, "networkInterfaceIPConfiguration", out JsonElement flatReference))
        {
            return TryReadNetworkInterfaceIpConfigurationReference(flatReference);
        }

        return null;
    }

    private static string? TryReadNetworkInterfaceIpConfigurationReference(JsonElement reference)
    {
        return AzureInventoryNetworkInterfaceIpConfigurationReferenceReader.TryReadArmId(reference);
    }

    private static string? TryReadPoolId(JsonElement pool)
    {
        if (!AzureExtractorJsonObjectElement.TryUnwrapObject(pool, out JsonElement poolElement))
        {
            return null;
        }

        if (!TryGetPropertyIgnoreCase(poolElement, "id", out JsonElement idElement))
        {
            return null;
        }

        return AzureInventoryNetworkInterfaceIpConfigurationReferenceReader.TryReadArmId(idElement);
    }

    private static string? TryReadBackendPoolReferenceId(JsonElement poolReference)
    {
        return AzureInventoryNetworkInterfaceIpConfigurationReferenceReader.TryReadArmId(poolReference);
    }

    private static bool TryGetBackendAddressPoolPropertiesBag(JsonElement pool, out JsonElement poolProperties)
    {
        if (!AzureExtractorJsonObjectElement.TryUnwrapObject(pool, out JsonElement poolElement))
        {
            poolProperties = default;

            return false;
        }

        if (TryGetPropertyIgnoreCase(poolElement, "properties", out JsonElement nested)
            && nested.ValueKind is JsonValueKind.Object)
        {
            poolProperties = nested;

            return true;
        }

        if (poolElement.ValueKind is JsonValueKind.Object
            && (TryGetPropertyIgnoreCase(poolElement, "backendIPConfigurations", out _)
                || TryGetPropertyIgnoreCase(poolElement, "loadBalancerBackendAddresses", out _)
                || TryGetPropertyIgnoreCase(poolElement, "backendAddresses", out _)))
        {
            poolProperties = poolElement;

            return true;
        }

        poolProperties = default;

        return false;
    }

    /// <summary>
    /// Hosted inventory may store each rule as a full ARM resource or as a flattened properties bag only.
    /// </summary>
    private static bool TryGetLoadBalancingRulePropertiesBag(JsonElement rule, out JsonElement ruleProperties)
    {
        if (TryGetPropertyIgnoreCase(rule, "properties", out JsonElement nested)
            && nested.ValueKind is JsonValueKind.Object)
        {
            ruleProperties = nested;

            return true;
        }

        if (rule.ValueKind is JsonValueKind.Object
            && (TryGetPropertyIgnoreCase(rule, "backendPort", out _)
                || TryGetPropertyIgnoreCase(rule, "backendAddressPool", out _)))
        {
            ruleProperties = rule;

            return true;
        }

        ruleProperties = default;

        return false;
    }

    private static int? TryReadBackendPort(JsonElement ruleProperties)
    {
        if (!TryGetPropertyIgnoreCase(ruleProperties, "backendPort", out JsonElement backendPortElement))
        {
            return null;
        }

        if (AzureInventoryArmTolerantScalarReader.TryReadInt32(backendPortElement, out int backendPort))
        {
            return backendPort;
        }

        return null;
    }

    private static bool TryGetPropertyIgnoreCase(
        JsonElement element,
        string propertyName,
        out JsonElement value)
    {
        foreach (JsonProperty property in element.EnumerateObject())
        {

            if (!property.Name.Equals(propertyName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            value = property.Value;

            return true;
        }

        value = default;

        return false;
    }
}
