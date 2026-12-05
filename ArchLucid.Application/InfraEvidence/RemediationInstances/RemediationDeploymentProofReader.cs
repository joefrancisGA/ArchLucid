using System.Text.Json;

using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.RemediationInstances;

/// <summary>Compares retained advisory proof to the latest available scoped capture, not to a live deployment.</summary>
public sealed record RemediationDeploymentProofReadback(string State, string VerifiedArtifactSha256,
    string? ObservedArtifactSha256 = null, DateTime? ObservedUtc = null);

internal static class RemediationDeploymentProofReader
{
    internal static async Task<RemediationDeploymentProofReadback?> ReadAsync(IAzureInventorySnapshotRepository repository,
        ScopeContext scope, RemediationInstanceRecord instance, CancellationToken ct)
    {
        var project = scope.ToProjectScopeKey();
        if (instance.CloudResourceId is not Guid resource || resource == Guid.Empty ||
            instance.VerificationSnapshotId is not Guid snapshotId || snapshotId == Guid.Empty ||
            !project.Matches(instance.TenantId, instance.WorkspaceId, instance.ProjectId) ||
            !TryReadVerifiedDigest(instance.VerificationResultJson, snapshotId, out string verified))
            return null;

        var unknown = new RemediationDeploymentProofReadback("unknown", verified);
        var prior = await repository.TryGetBySnapshotIdAsync(scope, snapshotId, ct);
        if (prior is null || prior.SnapshotId != snapshotId || !Usable(project, prior)
            || string.IsNullOrWhiteSpace(prior.SubscriptionId))
            return unknown;

        var (headers, _) = await repository.ListSnapshotsAsync(scope, 1, 2, prior.SubscriptionId, ct);
        if (headers is not [var latest, ..] || latest is null || !Usable(project, latest) ||
            !string.Equals(prior.SubscriptionId, latest.SubscriptionId, StringComparison.OrdinalIgnoreCase) ||
            latest.CapturedUtc < prior.CapturedUtc ||
            (latest.CapturedUtc == prior.CapturedUtc && latest.SnapshotId != snapshotId) ||
            (headers.Count > 1 && headers[1].CapturedUtc == latest.CapturedUtc))
            return unknown;

        var (resources, properties) = await repository.ListResourcesAndPropertiesByCloudResourceIdsAsync(
            scope, latest.SnapshotId, [resource], ct);
        var matches = resources.Where(row => row.CloudResourceId == resource).Take(2).ToArray();
        if (matches is not [var target] || target.TenantId != scope.TenantId || target.SnapshotId != latest.SnapshotId
            || target.ResourceRowId == Guid.Empty ||
            !string.Equals(target.SubscriptionId, latest.SubscriptionId, StringComparison.OrdinalIgnoreCase))
            return unknown;

        var observed = properties.Where(row => row.ResourceRowId == target.ResourceRowId &&
            string.Equals(row.PropertyKey, AdvisoryRemediationEvidence.ObservedDeployedArtifactProperty,
                StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
        if (observed is not [var property] || property.IsRedacted ||
            property.PropertyValue is not string digest || !IsDigest(digest))
            return unknown;

        bool matchesVerification = string.Equals(verified, digest, StringComparison.OrdinalIgnoreCase);
        if (latest.SnapshotId == snapshotId && !matchesVerification)
            return unknown;

        return new(matchesVerification ? "current" : "stale", verified, digest.ToLowerInvariant(), latest.CapturedUtc);
    }

    private static bool Usable(ProjectScopeKey scope, AzureInventorySnapshotRecord snapshot) =>
        snapshot.SnapshotId != Guid.Empty && scope.Matches(snapshot.TenantId, snapshot.WorkspaceId, snapshot.ProjectId)
        && snapshot.CapturedUtc.HasValue && snapshot.CaptureStatus == AzureInventoryCaptureStatus.Succeeded;

    private static bool TryReadVerifiedDigest(string? payload, Guid expectedSnapshot, out string verified)
    {
        verified = string.Empty;
        if (payload is not { Length: > 0 and <= 16384 })
            return false;
        try
        {
            using var json = JsonDocument.Parse(payload);
            var root = json.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("passed", out var passed)
                || passed.ValueKind != JsonValueKind.True ||
                !root.TryGetProperty("verificationSnapshotId", out var pin) || pin.ValueKind != JsonValueKind.String
                || !pin.TryGetGuid(out Guid id) || id != expectedSnapshot ||
                !root.TryGetProperty("verifiedDeploymentArtifactSha256", out var sha) || sha.ValueKind != JsonValueKind.String
                || sha.GetString() is not string digest || !IsDigest(digest))
                return false;

            verified = digest.ToLowerInvariant();
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool IsDigest(string value) => value.Length == 64 && value.All(Uri.IsHexDigit);
}
