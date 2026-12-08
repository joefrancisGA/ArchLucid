using System.Text.Json;

namespace ArchLucid.Core.AzureExtractor;

/// <summary>
///     Reads security rules from flattened <c>Microsoft.Network/networkSecurityGroups</c> properties (NR-02).
/// </summary>
public static class AzureInventoryNsgSecurityRuleParser
{
    public static IReadOnlyList<AzureInventoryNsgSecurityRule> Parse(
        IReadOnlyDictionary<string, string> properties)
    {
        ArgumentNullException.ThrowIfNull(properties);

        List<AzureInventoryNsgSecurityRule> explicitRules = ParseExplicitRuleProperties(properties);

        if (explicitRules.Count > 0)
        {
            return explicitRules;
        }

        if (!properties.TryGetValue("securityRules", out string? rulesJson)
            || string.IsNullOrWhiteSpace(rulesJson))
        {
            return [];
        }

        return ParseRulesJson(rulesJson);
    }

    private static List<AzureInventoryNsgSecurityRule> ParseExplicitRuleProperties(
        IReadOnlyDictionary<string, string> properties)
    {
        List<AzureInventoryNsgSecurityRule> rules = [];
        HashSet<string> indexes = [];

        foreach (string key in properties.Keys)
        {
            if (!key.StartsWith(InventoryDiagramNodeRelationshipPropertyKeys.NsgRulePrefix, StringComparison.OrdinalIgnoreCase)
                || !key.EndsWith(
                    InventoryDiagramNodeRelationshipPropertyKeys.NsgRuleProtocolSuffix,
                    StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string index = key[
                InventoryDiagramNodeRelationshipPropertyKeys.NsgRulePrefix.Length..^InventoryDiagramNodeRelationshipPropertyKeys.NsgRuleProtocolSuffix.Length];

            if (!indexes.Add(index))
            {
                continue;
            }

            rules.Add(new AzureInventoryNsgSecurityRule
            {
                RuleName = ReadRuleProperty(properties, index, InventoryDiagramNodeRelationshipPropertyKeys.NsgRuleNameSuffix),
                Protocol = ReadRuleProperty(properties, index, InventoryDiagramNodeRelationshipPropertyKeys.NsgRuleProtocolSuffix),
                SourcePortRange = ReadRuleProperty(properties, index, InventoryDiagramNodeRelationshipPropertyKeys.NsgRuleSourcePortRangeSuffix),
                DestinationPortRange = ReadRuleProperty(properties, index, InventoryDiagramNodeRelationshipPropertyKeys.NsgRuleDestinationPortRangeSuffix),
                DestinationPortRanges = ReadRulePortRangesProperty(properties, index),
                Direction = ReadRuleProperty(properties, index, InventoryDiagramNodeRelationshipPropertyKeys.NsgRuleDirectionSuffix),
                Access = ReadRuleProperty(properties, index, InventoryDiagramNodeRelationshipPropertyKeys.NsgRuleAccessSuffix),
                Priority = ReadRuleProperty(properties, index, InventoryDiagramNodeRelationshipPropertyKeys.NsgRulePrioritySuffix),
                SourceAddressPrefix = ReadRuleProperty(properties, index, InventoryDiagramNodeRelationshipPropertyKeys.NsgRuleSourceAddressPrefixSuffix),
                DestinationAddressPrefix = ReadRuleProperty(properties, index, InventoryDiagramNodeRelationshipPropertyKeys.NsgRuleDestinationAddressPrefixSuffix),
            });
        }

        return rules;
    }

    private static List<AzureInventoryNsgSecurityRule> ParseRulesJson(string rulesJson)
    {
        List<AzureInventoryNsgSecurityRule> rules = [];

        try
        {
            using JsonDocument document = JsonDocument.Parse(rulesJson);

            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                return rules;
            }

            foreach (JsonElement ruleElement in document.RootElement.EnumerateArray())
            {
                if (ruleElement.ValueKind is not JsonValueKind.Object)
                {
                    continue;
                }

                string? ruleName = TryReadString(ruleElement, "name");
                JsonElement propertiesElement = ruleElement;

                if (ruleElement.TryGetProperty("properties", out JsonElement nestedProperties)
                    && nestedProperties.ValueKind is JsonValueKind.Object)
                {
                    propertiesElement = nestedProperties;
                }

                rules.Add(new AzureInventoryNsgSecurityRule
                {
                    RuleName = ruleName,
                    Protocol = TryReadString(propertiesElement, "protocol"),
                    SourcePortRange = TryReadString(propertiesElement, "sourcePortRange"),
                    DestinationPortRange = TryReadString(propertiesElement, "destinationPortRange"),
                    DestinationPortRanges = TryReadStringArray(propertiesElement, "destinationPortRanges"),
                    Direction = TryReadString(propertiesElement, "direction"),
                    Access = TryReadString(propertiesElement, "access"),
                    Priority = TryReadString(propertiesElement, "priority"),
                    SourceAddressPrefix = TryReadString(propertiesElement, "sourceAddressPrefix"),
                    DestinationAddressPrefix = TryReadString(propertiesElement, "destinationAddressPrefix"),
                    SourceAddressPrefixes = TryReadStringArray(propertiesElement, "sourceAddressPrefixes"),
                    DestinationAddressPrefixes = TryReadStringArray(propertiesElement, "destinationAddressPrefixes"),
                    SourceApplicationSecurityGroupArmIds =
                        TryReadApplicationSecurityGroupArmIds(propertiesElement, "sourceApplicationSecurityGroups"),
                    DestinationApplicationSecurityGroupArmIds =
                        TryReadApplicationSecurityGroupArmIds(propertiesElement, "destinationApplicationSecurityGroups"),
                });
            }
        }
        catch (JsonException)
        {
            return rules;
        }

        return rules;
    }

    private static IReadOnlyList<string> ReadRulePortRangesProperty(
        IReadOnlyDictionary<string, string> properties,
        string index)
    {
        string keyPrefix = $"{InventoryDiagramNodeRelationshipPropertyKeys.NsgRulePrefix}{index}";
        string exactKey = $"{keyPrefix}.destinationPortRanges";

        if (!properties.TryGetValue(exactKey, out string? rangesJson) || string.IsNullOrWhiteSpace(rangesJson))
        {
            return [];
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(rangesJson);

            if (document.RootElement.ValueKind is not JsonValueKind.Array)
            {
                return [];
            }

            List<string> values = [];

            foreach (JsonElement entry in document.RootElement.EnumerateArray())
            {
                if (entry.ValueKind is not JsonValueKind.String)
                {
                    continue;
                }

                string? parsed = entry.GetString();

                if (!string.IsNullOrWhiteSpace(parsed))
                {
                    values.Add(parsed.Trim());
                }
            }

            return values;
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static string? ReadRuleProperty(
        IReadOnlyDictionary<string, string> properties,
        string index,
        string suffix)
    {
        string keyPrefix = $"{InventoryDiagramNodeRelationshipPropertyKeys.NsgRulePrefix}{index}";

        return ReadFlattenedPropertyValue(properties, keyPrefix, suffix);
    }

    private static string? ReadFlattenedPropertyValue(
        IReadOnlyDictionary<string, string> properties,
        string keyPrefix,
        string suffix)
    {
        string exactKey = $"{keyPrefix}{suffix}";

        if (properties.TryGetValue(exactKey, out string? exactValue) && !string.IsNullOrWhiteSpace(exactValue))
        {
            return exactValue.Trim();
        }

        foreach ((string propertyKey, string propertyValue) in properties)
        {
            if (string.Equals(propertyKey, exactKey, StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(propertyValue))
            {
                return propertyValue.Trim();
            }
        }

        return null;
    }

    private static string? TryReadString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out JsonElement value))
        {
            return null;
        }

        string? parsed = value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Number => value.GetRawText(),
            _ => null,
        };

        return string.IsNullOrWhiteSpace(parsed) ? null : parsed.Trim();
    }

    private static IReadOnlyList<string> TryReadStringArray(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out JsonElement value)
            || value.ValueKind is not JsonValueKind.Array)
        {
            return [];
        }

        List<string> values = [];

        foreach (JsonElement entry in value.EnumerateArray())
        {
            if (entry.ValueKind is not JsonValueKind.String)
            {
                continue;
            }

            string? parsed = entry.GetString();

            if (!string.IsNullOrWhiteSpace(parsed))
            {
                values.Add(parsed.Trim());
            }
        }

        return values;
    }

    private static IReadOnlyList<string> TryReadApplicationSecurityGroupArmIds(
        JsonElement propertiesElement,
        string propertyName)
    {
        if (!propertiesElement.TryGetProperty(propertyName, out JsonElement value))
        {
            return [];
        }

        if (value.ValueKind is not JsonValueKind.Array)
        {
            return [];
        }

        List<string> armIds = [];

        foreach (JsonElement entry in value.EnumerateArray())
        {
            if (entry.ValueKind is JsonValueKind.String)
            {
                string? parsed = entry.GetString();

                if (!string.IsNullOrWhiteSpace(parsed))
                {
                    armIds.Add(parsed.Trim());
                }

                continue;
            }

            if (entry.ValueKind is JsonValueKind.Object
                && entry.TryGetProperty("id", out JsonElement idElement)
                && idElement.ValueKind is JsonValueKind.String)
            {
                string? parsed = idElement.GetString();

                if (!string.IsNullOrWhiteSpace(parsed))
                {
                    armIds.Add(parsed.Trim());
                }
            }
        }

        return armIds;
    }
}
