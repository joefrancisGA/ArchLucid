using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Core.AzureExtractor;

/// <summary>Matches inbound-deny NSG rules that target application security groups on a NIC.</summary>
public static class AzureInventoryNsgApplicationSecurityGroupInboundDenyMatcher
{
    public static bool HasInboundDenyTargetingApplicationSecurityGroups(
        IReadOnlyDictionary<string, string> nsgProperties,
        IReadOnlyCollection<string> nicApplicationSecurityGroupArmIds)
    {
        ArgumentNullException.ThrowIfNull(nsgProperties);
        ArgumentNullException.ThrowIfNull(nicApplicationSecurityGroupArmIds);

        if (nicApplicationSecurityGroupArmIds.Count == 0)
        {
            return false;
        }

        HashSet<string> normalizedNicAsgs = nicApplicationSecurityGroupArmIds
            .Select(ArmResourceIdNormalizer.Normalize)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (AzureInventoryNsgSecurityRule rule in AzureInventoryNsgSecurityRuleParser.Parse(nsgProperties))
        {
            if (!string.Equals(rule.Direction, "Inbound", StringComparison.OrdinalIgnoreCase)
                || !string.Equals(rule.Access, "Deny", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            foreach (string applicationSecurityGroupArmId in rule.DestinationApplicationSecurityGroupArmIds
                         .Concat(rule.SourceApplicationSecurityGroupArmIds))
            {
                if (normalizedNicAsgs.Contains(ArmResourceIdNormalizer.Normalize(applicationSecurityGroupArmId)))
                {
                    return true;
                }
            }
        }

        return false;
    }
}