using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Core.AzureExtractor;

/// <summary>Finds NIC parents when only indexed <c>ipConfiguration.publicIPAddress.id</c> properties reference a public IP.</summary>
public static class AzureInventoryPublicIpReverseNicAttachmentResolver
{
    private const string PublicIpReferencePrefix = "ipConfiguration.publicIPAddress.id";

    public static void CollectNicParentsReferencingPublicIp(
        string publicIpArmId,
        IEnumerable<(string ResourceArmId, IReadOnlyDictionary<string, string> Properties)> resources,
        ISet<string> parentArmIds)
    {
        if (string.IsNullOrWhiteSpace(publicIpArmId))
        {
            return;
        }

        string normalizedPublicIp = ArmResourceIdNormalizer.Normalize(publicIpArmId);

        foreach ((string resourceArmId, IReadOnlyDictionary<string, string> properties) in resources)
        {
            if (string.IsNullOrWhiteSpace(resourceArmId)
                || !resourceArmId.Contains("/networkInterfaces/", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            foreach (string referencedPublicIpId in AzureInventoryIndexedPropertyValueReader.ReadValues(
                         properties,
                         PublicIpReferencePrefix))
            {
                if (string.Equals(
                        ArmResourceIdNormalizer.Normalize(referencedPublicIpId),
                        normalizedPublicIp,
                        StringComparison.OrdinalIgnoreCase))
                {
                    parentArmIds.Add(ArmResourceIdNormalizer.Normalize(resourceArmId));
                }
            }
        }
    }
}