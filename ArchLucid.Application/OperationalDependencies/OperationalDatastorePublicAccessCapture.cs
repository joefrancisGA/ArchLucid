using System.Collections.Frozen;

using ArchLucid.Core.InfraEvidence;

using Access = ArchLucid.Core.InfraEvidence.AzureInventoryPublicNetworkAccessResolver.ObservedPublicAccess;

namespace ArchLucid.Application.OperationalDependencies;

/// <summary>Only the normalized public-network setting and its native anchor leave the inventory projection.</summary>
internal sealed record OperationalDatastorePublicAccessCapture(OperationalDependencySnapshot Source, Guid ResourceRowId, Access State)
{
    internal static bool IsSupportedStorageId(string id)
    {
        if (!id.StartsWith("arm:/subscriptions/", StringComparison.Ordinal) || id.Any(char.IsWhiteSpace)
            || id.Contains('?') || id.Contains('#'))
            return false;

        string[] segments = id[5..].Split('/');
        return segments.Length == 8 && segments.All(segment => segment.Length > 0)
            && segments[2] == "resourcegroups" && segments[4] == "providers"
            && segments[5] == "microsoft.storage" && segments[6] == "storageaccounts";
    }

    internal static IReadOnlyDictionary<string, OperationalDatastorePublicAccessCapture>? Read(
        OperationalDependencySnapshot source, AzureInventorySnapshotDetailReadModel snapshot, string? targetId, CancellationToken ct)
    {
        if (targetId is null || targetId.Length > 2048 || !IsSupportedStorageId(targetId))
            return null;

        string nativeId = targetId[4..];
        AzureInventoryResourceRecord[] candidates = snapshot.Resources.Where(row =>
            ArmResourceIdNormalizer.Normalize(row.AzureResourceId) == nativeId).Take(2).ToArray();
        if (candidates is not [var candidate] || candidate.ResourceRowId == Guid.Empty || candidate.IsUnknownType
            || !string.Equals(candidate.ResourceType, "Microsoft.Storage/storageAccounts", StringComparison.OrdinalIgnoreCase)
            || snapshot.Resources.Count(row => row.ResourceRowId == candidate.ResourceRowId) != 1)
        {
            return null;
        }

        Guid id = candidate.ResourceRowId;
        var properties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in snapshot.Properties)
        {
            ct.ThrowIfCancellationRequested();
            if (row.ResourceRowId != id || !AccessKey(row.PropertyKey))
                continue;

            if (row.IsRedacted || string.IsNullOrWhiteSpace(row.PropertyValue))
                return null;

            string current = row.PropertyValue.Trim();
            if (properties.TryGetValue(row.PropertyKey, out string? existing)
                && !string.Equals(current, existing, StringComparison.OrdinalIgnoreCase))
                return null;

            properties[row.PropertyKey] = current;
        }

        Access value = AzureInventoryPublicNetworkAccessResolver.ResolvePublicAccess(properties);
        return value == Access.Unknown ? null : new Dictionary<string, OperationalDatastorePublicAccessCapture>(StringComparer.Ordinal)
        {
            [targetId] = new OperationalDatastorePublicAccessCapture(source, id, value),
        }.ToFrozenDictionary(StringComparer.Ordinal);
    }

    private static bool AccessKey(string? key) => string.Equals(key, "publicNetworkAccess", StringComparison.OrdinalIgnoreCase)
        || string.Equals(key, "properties.publicNetworkAccess", StringComparison.OrdinalIgnoreCase);
}
