using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Core.AzureExtractor;

/// <summary>Reads application security group ARM ids bound to a network interface property bag.</summary>
public static class AzureInventoryNicApplicationSecurityGroupReader
{
    public static IReadOnlyList<string> ReadArmIds(IReadOnlyDictionary<string, string> properties)
    {
        ArgumentNullException.ThrowIfNull(properties);

        HashSet<string> armIds = new(StringComparer.OrdinalIgnoreCase);

        foreach (string armId in AzureInventoryIndexedPropertyValueReader.ReadValues(
                     properties,
                     "ipConfiguration.applicationSecurityGroups.id"))
        {
            armIds.Add(ArmResourceIdNormalizer.Normalize(armId));
        }

        if (properties.TryGetValue("applicationSecurityGroups", out string? json)
            && !string.IsNullOrWhiteSpace(json))
        {
            foreach (string armId in AzureInventoryJsonArmIdArrayReader.ReadArmIds(json))
            {
                armIds.Add(ArmResourceIdNormalizer.Normalize(armId));
            }
        }

        return armIds.ToArray();
    }
}