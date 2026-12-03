using System.Text.Json;

using ArchLucid.Application.Analysis;
using ArchLucid.Persistence.BlobStore;
using ArchLucid.Persistence.Serialization;

using Azure;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.InfraEvidence.EvidenceContradictions;

/// <summary>Retains the bounded advisory projection behind an exact, content-addressed assessment pin.</summary>
public sealed class EvidenceContradictionArtifact(IArtifactBlobStore blobs, ILogger<EvidenceContradictionArtifact> logger)
{
    private const string Container = "artifact-contents";
    private const int SchemaVersion = 1;
    private const int MaxCharacters = 48_000;

    internal async Task<string?> TryWriteAsync(PinnedEvidenceContradiction pinned, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (!blobs.CanWrite)
            return null;

        var identity = Identity.For(pinned.Pin);
        string json = JsonSerializer.Serialize(
            new StoredEvidence(SchemaVersion, identity, pinned.ResourceId, pinned.Product, pinned.SubjectKey, pinned.Observations),
            AuditJsonSerializationOptions.Instance);
        if (json.Length > MaxCharacters)
            return null;

        string digest = AnalysisDependencyFingerprint.Digest(json);
        string key = Key(identity, digest);
        try
        {
            if (await blobs.TryGetExistingUriAsync(Container, key, ct).ConfigureAwait(false) is null)
                _ = await blobs.WriteAsync(Container, key, json, ct).ConfigureAwait(false);
            return digest;
        }
        catch (Exception ex) when (ex is IOException or RequestFailedException or UnauthorizedAccessException)
        {
            logger.LogWarning("The scoped contradiction evidence could not be retained.");
            return null;
        }
    }

    internal async Task<PinnedEvidenceContradiction?> TryReadAsync(EvidenceContradictionReporter.EvidencePin authorizedPin,
        string? recordedDigest, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (!PinnedEvidenceContradiction.HasCompletePin(authorizedPin) || recordedDigest is not { Length: 64 }
            || !PinnedEvidenceContradiction.IsDigest(recordedDigest))
            return null;

        var identity = Identity.For(authorizedPin);
        try
        {
            string? uri = await blobs.TryGetExistingUriAsync(Container, Key(identity, recordedDigest), ct).ConfigureAwait(false);
            string? json = uri is null ? null : await blobs.ReadAsync(uri, ct).ConfigureAwait(false);
            if (json is null || json.Length > MaxCharacters
                || !string.Equals(AnalysisDependencyFingerprint.Digest(json), recordedDigest, StringComparison.Ordinal))
                return null;

            var record = JsonSerializer.Deserialize<StoredEvidence>(json, AuditJsonSerializationOptions.Instance);
            return record is { Version: SchemaVersion } && record.Pin == identity
                ? PinnedEvidenceContradiction.FromTrustedEvidence(authorizedPin, record.ResourceId, record.Product,
                    record.SubjectKey, record.Observations)
                : null;
        }
        catch (Exception ex) when (ex is IOException or RequestFailedException or UnauthorizedAccessException or JsonException)
        {
            logger.LogWarning("The scoped contradiction evidence could not be verified.");
            return null;
        }
    }

    private static string Key(Identity pin, string digest) =>
        $"contradiction-review/{pin.Tenant:N}/{pin.Workspace:N}/{pin.Project:N}/{pin.Snapshot:N}/{pin.Assessment:N}/{pin.Artifact:N}/{digest}.json";

    private sealed record Identity(Guid Tenant, Guid Workspace, Guid Project, Guid Snapshot, Guid Assessment, Guid Artifact,
        string EvidenceFingerprint)
    {
        internal static Identity For(EvidenceContradictionReporter.EvidencePin pin) => new(
            pin.Binding.Scope.TenantId, pin.Binding.Scope.WorkspaceId, pin.Binding.Scope.ProjectId,
            pin.Binding.Scope.SnapshotId, pin.AssessmentId, pin.EvidenceArtifactId, pin.Binding.EvidenceFingerprint);
    }

    private sealed record StoredEvidence(int Version, Identity Pin, Guid ResourceId, string Product, string SubjectKey,
        IReadOnlyList<PinnedContradictionObservation>? Observations);
}
