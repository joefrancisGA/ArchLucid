using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

using ArchLucid.Core.Scoping;
using ArchLucid.Core.Security;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

internal sealed record RuntimeCertificateObservationRequest(
    Guid TenantId, Guid WorkspaceId, Guid ProjectId, string RuntimeId, RuntimeCertificatePurpose Purpose);

internal sealed record RuntimeCertificateAttestation(
    int SchemaVersion, string Kind, string KeyId, RuntimeCertificateObservationRequest Scope,
    DateTimeOffset IssuedAt, DateTimeOffset ExpiresAt, DateTimeOffset CapturedAt,
    string LeafCertificate, string[] TrustAnchors, string[] Intermediates, string[] DistrustedSha256,
    RuntimeRevocationPolicy RevocationPolicy);

/// <summary>
/// Server-owned collector registry. Authorize the collector key for the complete request
/// (tenant, workspace, project, runtime and purpose) or return null. Do not accept a key
/// from the envelope, the caller, or unverified inventory.
/// </summary>
internal interface IRuntimeCertificateCollectorKeySource
{
    Task<byte[]?> ReadAuthorizedSigningKeyAsync(
        RuntimeCertificateObservationRequest request, string keyId, CancellationToken cancellationToken);
}

/// <summary>Provenance and point-in-time path evaluation. No proof means no path or evidence reference.</summary>
internal sealed record RuntimeCertificateEvidenceAssessment(
    RuntimeCertificateTrustResult? PathAssessment, string? CollectorKeyId, string? EvidenceReference)
{
    internal RuntimeCertificateTrust Trust => PathAssessment?.Trust ?? RuntimeCertificateTrust.Unknown;
}

/// <summary>Offline gate for one signed certificate observation. No host services are registered here.</summary>
internal sealed class RuntimeCertificateEvidenceVerifier(IRuntimeCertificateCollectorKeySource keySource, TimeProvider clock)
{
    internal const string AttestationKind = "archlucid.securenow.runtime-certificate";
    private const int MaximumPayloadBytes = 1024 * 1024;
    private static readonly TimeSpan MaximumAge = TimeSpan.FromMinutes(15);
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        AllowDuplicateProperties = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };
    private static readonly RuntimeCertificateEvidenceAssessment Unknown = new(null, null, null);

    internal async Task<RuntimeCertificateEvidenceAssessment> AssessAsync(
        ScopeContext? authorizedScope, RuntimeCertificateObservationRequest? request,
        string? expectedLeafSha256, SignedRuntimeObservationEnvelope? envelope,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (authorizedScope is null || request is null || authorizedScope.TenantId == Guid.Empty
            || authorizedScope.WorkspaceId == Guid.Empty
            || authorizedScope.ProjectId == Guid.Empty || request.TenantId != authorizedScope.TenantId
            || request.WorkspaceId != authorizedScope.WorkspaceId || request.ProjectId != authorizedScope.ProjectId
            || string.IsNullOrWhiteSpace(request.RuntimeId)
            || request.Purpose is not (RuntimeCertificatePurpose.TlsServer or RuntimeCertificatePurpose.CodeSigning)
            || expectedLeafSha256 is not { Length: 64 } || !expectedLeafSha256.All(Uri.IsHexDigit)
            || envelope is null || string.IsNullOrWhiteSpace(envelope.KeyId) || envelope.KeyId.Length > 128
            || envelope.Payload is not { Length: > 0 and <= MaximumPayloadBytes }
            || envelope.Signature is not { Length: 64 })
        {
            return Unknown;
        }

        // Authenticate exactly the bytes we parse, despite mutable buffers crossing an await.
        byte[] payload = envelope.Payload.ToArray();
        byte[] signature = envelope.Signature.ToArray();
        try
        {
            byte[]? key = await keySource.ReadAuthorizedSigningKeyAsync(request, envelope.KeyId, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (!RuntimeAttestationSignature.Verify(key, payload, signature))
                return Unknown;

            RuntimeCertificateAttestation? proof = JsonSerializer.Deserialize<RuntimeCertificateAttestation>(payload, JsonOptions);
            DateTimeOffset now = clock.GetUtcNow();
            if (proof is null || proof.SchemaVersion != 1 || proof.Kind != AttestationKind
                || proof.KeyId != envelope.KeyId || proof.Scope != request
                || proof.IssuedAt > now || proof.ExpiresAt <= now
                || proof.ExpiresAt - proof.IssuedAt > MaximumAge
                || proof.CapturedAt > proof.IssuedAt || now - proof.CapturedAt > MaximumAge
                || string.IsNullOrWhiteSpace(proof.LeafCertificate)
                || proof.TrustAnchors is null || proof.Intermediates is null || proof.DistrustedSha256 is null
                || !Enum.IsDefined(proof.RevocationPolicy))
            {
                return Unknown;
            }

            RuntimeCertificateScope certificateScope = new(request.TenantId, request.RuntimeId, request.Purpose);
            RuntimeCertificateTrustEvidence pathEvidence = new(certificateScope, proof.CapturedAt,
                proof.TrustAnchors, proof.Intermediates, proof.DistrustedSha256, proof.RevocationPolicy);
            RuntimeCertificateTrustResult path = RuntimeCertificateTrustAssessment.Evaluate(
                certificateScope, proof.LeafCertificate, pathEvidence);
            if (!string.Equals(path.LeafSha256, expectedLeafSha256, StringComparison.OrdinalIgnoreCase))
                return Unknown;

            string digest = Convert.ToHexString(SHA256.HashData(payload));
            return new(path, proof.KeyId, $"runtime-certificate-attestation:sha256:{digest}");
        }
        catch (Exception exception) when (exception is CryptographicException or JsonException
            or UnauthorizedAccessException or HttpRequestException or IOException or TimeoutException)
        {
            return Unknown;
        }
    }
}
