using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

internal static class InventoryStorageSharedKeyVerifier
{
    internal static bool MentionsSetting(string? text) => text is not null &&
        (text.Contains("allowSharedKeyAccess", StringComparison.OrdinalIgnoreCase)
         || text.Contains("allow_shared_key_access", StringComparison.OrdinalIgnoreCase)
         || text.Contains("shared key access", StringComparison.OrdinalIgnoreCase)
         || text.Contains("shared-key access", StringComparison.OrdinalIgnoreCase)
         || text.Contains("shared key authentication", StringComparison.OrdinalIgnoreCase));

    internal static async Task<StorageSharedKeyVerification> VerifyAsync(
        IAzureInventorySnapshotRepository snapshots, ScopeContext scope, Guid snapshotId, Guid resourceId,
        TimeProvider clock, CancellationToken cancellationToken)
    {
        StorageSharedKeyVerification unverified = new(resourceId, StorageSharedKeyVerificationOutcome.Unverified);
        const string key = AzureInventoryStorageSharedKeyAccessResolver.AllowSharedKeyAccessPropertyKey;
        var observation = await ScopedInventoryStorageSetting.TryReadAsync(
            snapshots, scope, snapshotId, resourceId, key, clock, cancellationToken);
        if (observation is not { } recorded)
            return unverified;

        var state = AzureInventoryStorageSharedKeyAccessResolver.Resolve(new Dictionary<string, string> { [key] = recorded.Value });
        if (state == AzureInventoryStorageSharedKeyAccessState.AllowedPlatformDefault)
            return unverified;

        bool enabled = state == AzureInventoryStorageSharedKeyAccessState.Enabled;
        return new(resourceId, enabled ? StorageSharedKeyVerificationOutcome.Contradicted
            : StorageSharedKeyVerificationOutcome.Verified, snapshotId, recorded.CapturedUtc, recorded.RowId)
        {
            TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId,
            ObservedEnabled = enabled,
        };
    }

}
