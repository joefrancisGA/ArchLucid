using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Core.AzureExtractor;

/// <summary>Resolves attachment parents for public IPs from flattened inventory property keys.</summary>
public static class AzureInventoryPublicIpAttachmentParentResolver
{
    public static void TryCollectParentArmId(
        string propertyKey,
        string? propertyValue,
        bool isRedacted,
        ISet<string> parentArmIds)
    {
        if (isRedacted || string.IsNullOrWhiteSpace(propertyValue))
        {
            return;
        }

        if (propertyKey.Equals("ipConfiguration.id", StringComparison.OrdinalIgnoreCase))
        {
            string? parentArmId = AzureInventoryPublicIpConfigurationParentResolver.TryResolveParentArmId(propertyValue);

            if (!string.IsNullOrWhiteSpace(parentArmId))
            {
                parentArmIds.Add(ArmResourceIdNormalizer.Normalize(parentArmId));
            }

            return;
        }

        if (propertyKey.Equals("natGateway.id", StringComparison.OrdinalIgnoreCase))
        {
            parentArmIds.Add(ArmResourceIdNormalizer.Normalize(propertyValue));
        }
    }
}