namespace ArchLucid.Core.InfraEvidence;

/// <summary>Scopes a single inventory-change delivery observation stream (FND-124).</summary>
public sealed record InventoryChangeDeliveryStreamKey(
    Guid TenantId,
    Guid WorkspaceId,
    Guid ProjectId,
    string SubscriptionId)
{
    public static InventoryChangeDeliveryStreamKey FromScope(Guid tenantId, Guid workspaceId, Guid projectId, string? subscriptionId)
    {
        string normalized = string.IsNullOrWhiteSpace(subscriptionId)
            ? string.Empty
            : subscriptionId.Trim();

        return new InventoryChangeDeliveryStreamKey(tenantId, workspaceId, projectId, normalized);
    }
}