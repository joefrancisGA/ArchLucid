using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>Reads one explicit value from a fresh, fully scope-bound Azure Storage observation.</summary>
internal static class ScopedInventoryStorageSetting
{
    internal static async Task<(string Value, Guid RowId, DateTime CapturedUtc)?> TryReadAsync(
        IAzureInventorySnapshotRepository snapshots, ScopeContext scope, Guid snapshotId, Guid resourceId,
        string propertyKey, TimeProvider clock, CancellationToken cancellationToken)
    {
        if (scope.TenantId == Guid.Empty || scope.WorkspaceId == Guid.Empty || scope.ProjectId == Guid.Empty ||
            snapshotId == Guid.Empty || resourceId == Guid.Empty)
            return null;

        AzureInventorySnapshotRecord? header = await snapshots.TryGetBySnapshotIdAsync(scope, snapshotId, cancellationToken);
        DateTime now = clock.GetUtcNow().UtcDateTime;
        if (header is not { CaptureStatus: AzureInventoryCaptureStatus.Succeeded, CapturedUtc: DateTime captured } ||
            header.SnapshotId != snapshotId || header.TenantId != scope.TenantId ||
            header.WorkspaceId != scope.WorkspaceId || header.ProjectId != scope.ProjectId ||
            captured > now || now - captured > TimeSpan.FromHours(24))
            return null;

        var (resources, properties) = await snapshots.ListResourcesAndPropertiesByCloudResourceIdsAsync(
            scope, snapshotId, [resourceId], cancellationToken);
        if (resources.Count != 1)
            return null;

        AzureInventoryResourceRecord resource = resources[0];
        if (resource.SnapshotId != snapshotId || resource.TenantId != scope.TenantId ||
            resource.CloudResourceId != resourceId || resource.ResourceRowId == Guid.Empty ||
            !string.Equals(resource.ResourceType, "Microsoft.Storage/storageAccounts", StringComparison.OrdinalIgnoreCase))
            return null;

        AzureInventoryResourcePropertyReadModel[] values = properties.Where(p =>
            p.ResourceRowId == resource.ResourceRowId &&
            (string.Equals(p.PropertyKey, propertyKey, StringComparison.OrdinalIgnoreCase) ||
             string.Equals(p.PropertyKey, $"properties.{propertyKey}", StringComparison.OrdinalIgnoreCase)))
            .Take(2).ToArray();
        if (values.Length != 1 || values[0].IsRedacted || values[0].PropertyValue is not string rawValue)
            return null;

        return (rawValue, resource.ResourceRowId, DateTime.SpecifyKind(captured, DateTimeKind.Utc));
    }
}
