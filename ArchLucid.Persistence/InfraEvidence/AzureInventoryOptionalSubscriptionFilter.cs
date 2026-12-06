namespace ArchLucid.Persistence.InfraEvidence;

/// <summary>
///     Optional Azure subscription query filters. Snapshot list already trims padded tokens;
///     other InfraEvidence readers must share that rule so <c>?subscriptionId=</c> query strings
///     still match stored ARM GUIDs.
/// </summary>
internal static class AzureInventoryOptionalSubscriptionFilter
{
    internal static string? Normalize(string? subscriptionId) =>
        string.IsNullOrWhiteSpace(subscriptionId) ? null : subscriptionId.Trim();
}
