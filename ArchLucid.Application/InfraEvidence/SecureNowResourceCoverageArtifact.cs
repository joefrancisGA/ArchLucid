using System.Text.Json;

using ArchLucid.Application.Analysis;
using ArchLucid.Application.Common.Analysis;
using ArchLucid.Contracts.Analysis;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.BlobStore;
using ArchLucid.Persistence.Serialization;

using Azure;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>Stores the versioned display projection behind the scoped, fenced recovery receipt.</summary>
public sealed class SecureNowResourceCoverageArtifact(IArtifactBlobStore blobs, ILogger<SecureNowResourceCoverageArtifact> logger)
{
    private const string Container = "artifact-contents";

    internal async Task<string?> TryWriteAsync(
        ProjectSnapshotScopeKey scope, ResourceAnalysisCoverageDetail detail, CancellationToken ct)
    {
        if (!blobs.CanWrite || !Matches(scope, detail))
            return null;

        string json = JsonSerializer.Serialize(detail, AuditJsonSerializationOptions.Instance);
        string digest = AnalysisDependencyFingerprint.Digest(json);
        string key = Key(scope, digest);

        try
        {
            if (await blobs.TryGetExistingUriAsync(Container, key, ct) is null)
                _ = await blobs.WriteAsync(Container, key, json, ct);

            return digest;
        }
        catch (Exception ex) when (ex is IOException or RequestFailedException or UnauthorizedAccessException)
        {
            logger.LogWarning("SecureNow resource coverage detail could not be retained for the scoped snapshot.");
            return null;
        }
    }

    internal async Task<ResourceAnalysisCoverageDetail?> TryReadAsync(
        ProjectSnapshotScopeKey scope, string? digest, CancellationToken ct)
    {
        if (digest is not { Length: 64 } || !digest.All(Uri.IsHexDigit))
            return null;

        try
        {
            // Never take a blob address from a request or from a serialized checkpoint.
            string? uri = await blobs.TryGetExistingUriAsync(Container, Key(scope, digest), ct);
            string? json = uri is null ? null : await blobs.ReadAsync(uri, ct);

            if (json is null || !string.Equals(AnalysisDependencyFingerprint.Digest(json), digest, StringComparison.Ordinal))
                return null;

            var detail = JsonSerializer.Deserialize<ResourceAnalysisCoverageDetail>(json, AuditJsonSerializationOptions.Instance);
            return detail is not null && Matches(scope, detail) ? detail : null;
        }
        catch (Exception ex) when (ex is IOException or RequestFailedException or UnauthorizedAccessException or JsonException)
        {
            logger.LogWarning("SecureNow resource coverage detail could not be verified for the scoped snapshot.");
            return null;
        }
    }

    private static bool Matches(ProjectSnapshotScopeKey scope, ResourceAnalysisCoverageDetail detail) =>
        detail.Schema == ResourceAnalysisCoverageProjection.Schema && detail.EvidenceArtifactId == scope.SnapshotId;

    private static string Key(ProjectSnapshotScopeKey scope, string digest) =>
        $"analysis-coverage/{scope.TenantId:N}/{scope.WorkspaceId:N}/{scope.ProjectId:N}/{scope.SnapshotId:N}/{digest}.json";
}
