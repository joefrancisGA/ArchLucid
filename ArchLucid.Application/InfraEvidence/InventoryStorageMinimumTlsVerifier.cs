using ArchLucid.Application.Analysis;
using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Core.Findings;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

internal static class InventoryStorageMinimumTlsVerifier
{
    internal static bool MentionsMinimumTls(string? text) =>
        text is not null && (text.Contains("minimum TLS", StringComparison.OrdinalIgnoreCase)
            || text.Contains("minimal TLS", StringComparison.OrdinalIgnoreCase)
            || text.Contains("min TLS", StringComparison.OrdinalIgnoreCase)
            || text.Contains("minimumTlsVersion", StringComparison.OrdinalIgnoreCase)
            || text.Contains("minTlsVersion", StringComparison.OrdinalIgnoreCase)
            || text.Contains("min_tls_version", StringComparison.OrdinalIgnoreCase));

    internal static async Task<StorageMinimumTlsVerification> VerifyAsync(
        IAzureInventorySnapshotRepository snapshots, ScopeContext scope, Guid snapshotId, Guid resourceId,
        TimeProvider clock, CancellationToken cancellationToken)
    {
        StorageMinimumTlsVerification unverified = new(resourceId, StorageMinimumTlsOutcome.Unverified);
        var observed = await ScopedInventoryStorageSetting.TryReadAsync(
            snapshots, scope, snapshotId, resourceId, "minimumTlsVersion", clock, cancellationToken);
        if (observed is not { } evidence)
            return unverified;

        string version = DeclarationInventorySecurityPropertyValueComparer.ComparableToken(
            DeclarationSecurityPropertyLogicalNames.MinimumTlsVersion, evidence.Value);
        if (version is not ("1.0" or "1.1" or "1.2" or "1.3"))
            return unverified;

        StorageMinimumTlsOutcome outcome = version == StorageMinimumTlsVerification.ExpectedVersion
            ? StorageMinimumTlsOutcome.Verified : StorageMinimumTlsOutcome.Contradicted;
        return new(resourceId, outcome, snapshotId, evidence.CapturedUtc,
            evidence.RowId, version)
        {
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
        };
    }
}
