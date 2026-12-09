using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.RemediationInstances;

internal static class RemediationInstanceInventoryControlPropertyReader
{
    internal const string AllowBlobPublicAccessKey = "allowBlobPublicAccess";

    internal static async Task<bool?> TryReadAllowBlobPublicAccessAsync(
        IAzureInventorySnapshotRepository repository,
        ScopeContext scope,
        RemediationInstanceRecord instance,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(instance);

        if (instance.CloudResourceId is not Guid resourceId || resourceId == Guid.Empty
            || instance.VerificationSnapshotId is not Guid snapshotId || snapshotId == Guid.Empty)
        {
            return null;
        }

        ProjectScopeKey project = scope.ToProjectScopeKey();

        if (!project.Matches(instance.TenantId, instance.WorkspaceId, instance.ProjectId))
        {
            return null;
        }

        AzureInventorySnapshotRecord? header = await repository.TryGetBySnapshotIdAsync(scope, snapshotId, cancellationToken)
            .ConfigureAwait(false);

        if (header is null || header.SnapshotId != snapshotId || string.IsNullOrWhiteSpace(header.SubscriptionId))
        {
            return null;
        }

        (_, IReadOnlyList<AzureInventoryResourcePropertyReadModel> properties) =
            await repository.ListResourcesAndPropertiesByCloudResourceIdsAsync(
                scope,
                snapshotId,
                [resourceId],
                cancellationToken)
            .ConfigureAwait(false);

        string? raw = properties
            .Where(row => string.Equals(row.PropertyKey, AllowBlobPublicAccessKey, StringComparison.OrdinalIgnoreCase))
            .Select(row => row.PropertyValue)
            .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));

        if (raw is null)
        {
            return null;
        }

        if (string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (string.Equals(raw, "false", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return null;
    }
}