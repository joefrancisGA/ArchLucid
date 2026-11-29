using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.Mermaid;

/// <summary>Resolves a subscription-qualified inventory resource group, preferring the resource's ARM identity.</summary>
internal static class AzureInventorySnapshotResourceGroupScope
{
    public static string? Resolve(string? armId, string? subscriptionId, string? resourceGroup)
    {
        if (ArmResourceIdNormalizer.TryGetResourceGroupName(armId, out string armGroup))
        {
            string[] parts = armId!.Split(
                '/', 5, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            return $"/subscriptions/{parts[1]}/resourcegroups/{armGroup}";
        }

        return string.IsNullOrWhiteSpace(subscriptionId) || string.IsNullOrWhiteSpace(resourceGroup)
            ? null
            : $"/subscriptions/{subscriptionId.Trim()}/resourcegroups/{resourceGroup.Trim()}";
    }
}
