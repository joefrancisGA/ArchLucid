using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;

using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Security;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Suite", "Application")]
[Trait("Category", "Unit")]
public sealed class RuntimeCertificateEvidenceVerifierTests : IDisposable
{
    private const string KeyId = "collector-1";
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 18, 0, 0, TimeSpan.Zero);
    private static readonly RuntimeCertificateObservationRequest Request = new(
        new Guid("b7932a8b-1362-44ec-97c5-d439948b5848"), new Guid("6ff7fe18-1838-41d3-a035-80c14755cc32"),
        new Guid("c378955a-9dbc-42d9-b103-f5c3452737b4"), "runtime-01", RuntimeCertificatePurpose.TlsServer);

    private readonly ECDsa collector = ECDsa.Create(ECCurve.NamedCurves.nistP256);
    private readonly X509Certificate2 root;
    private readonly X509Certificate2 leaf;
    private readonly KeySource keys;
    private readonly RuntimeCertificateEvidenceVerifier verifier;

    public RuntimeCertificateEvidenceVerifierTests()
    {
        using RSA rootKey = RSA.Create(2048);
        CertificateRequest ca = new("CN=Offline evidence test root", rootKey, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        ca.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        ca.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign, true));
        root = ca.CreateSelfSigned(Now.AddDays(-1), Now.AddDays(1));

        using RSA leafKey = RSA.Create(2048);
        CertificateRequest server = new("CN=offline.example", leafKey, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        server.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        server.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new("1.3.6.1.5.5.7.3.1")], true));
        leaf = server.Create(root, Now.AddDays(-1), Now.AddDays(1), [1]);
        keys = new(collector.ExportSubjectPublicKeyInfo());
        verifier = new(keys, new FixedClock());
    }

    [Fact]
    public async Task Authorized_fresh_proof_links_exact_leaf_collector_path_and_evidence_digest()
    {
        RuntimeCertificateAttestation proof = Proof() with { CapturedAt = Now.AddMinutes(-15) };
        SignedRuntimeObservationEnvelope signed = Sign(proof);

        RuntimeCertificateEvidenceAssessment result = await Assess(signed);

        Assert.Equal(RuntimeCertificateTrust.Trusted, result.Trust);
        Assert.Equal(Request, keys.Request);
        Assert.Equal(KeyId, keys.KeyId);
        Assert.Equal(KeyId, result.CollectorKeyId);
        Assert.Equal("runtime-certificate-attestation:sha256:" + Convert.ToHexString(SHA256.HashData(signed.Payload)),
            result.EvidenceReference);
        Assert.NotNull(result.PathAssessment);
        Assert.Equal(proof.CapturedAt, result.PathAssessment.EvaluatedAtUtc);
        Assert.Equal(CertificateTimeValidity.Current, result.PathAssessment.LeafValidity);
        Assert.Equal(new[] { Fingerprint(leaf), Fingerprint(root) }, result.PathAssessment.ChainSha256);
    }

    [Fact]
    public async Task Missing_proof_and_request_outside_host_scope_are_unknown_without_key_lookup()
    {
        AssertUnknown(await Assess(null));
        SignedRuntimeObservationEnvelope signed = Sign(Proof());
        ScopeContext scope = HostScope();
        scope.WorkspaceId = Guid.Empty;
        AssertUnknown(await verifier.AssessAsync(scope, Request, Fingerprint(leaf), signed));
        AssertUnknown(await verifier.AssessAsync(null, Request, Fingerprint(leaf), signed));
        AssertUnknown(await verifier.AssessAsync(HostScope(), null, Fingerprint(leaf), signed));
        Assert.Equal(0, keys.Calls);
    }

    [Theory]
    [InlineData("tenant")]
    [InlineData("workspace")]
    [InlineData("project")]
    [InlineData("runtime")]
    [InlineData("purpose")]
    public async Task Valid_signature_cannot_move_evidence_to_another_scope(string field)
    {
        Guid otherId = new("947ad0da-a95c-4746-95dc-a1c6bb72d36b");
        RuntimeCertificateObservationRequest foreign = field switch
        {
            "tenant" => Request with { TenantId = otherId },
            "workspace" => Request with { WorkspaceId = otherId },
            "project" => Request with { ProjectId = otherId },
            "runtime" => Request with { RuntimeId = "runtime-02" },
            _ => Request with { Purpose = RuntimeCertificatePurpose.CodeSigning }
        };

        AssertUnknown(await Assess(Sign(Proof() with { Scope = foreign })));
        Assert.Equal(Request, keys.Request);
    }

    [Theory]
    [InlineData("old-capture")]
    [InlineData("future-capture")]
    [InlineData("future-issue")]
    [InlineData("expired")]
    [InlineData("long-lived")]
    [InlineData("missing-capture")]
    public async Task Stale_future_or_missing_time_is_unknown_even_when_signed(string time)
    {
        RuntimeCertificateAttestation original = Proof();
        RuntimeCertificateAttestation invalid = time switch
        {
            "old-capture" => original with { CapturedAt = Now.AddMinutes(-15).AddTicks(-1) },
            "future-capture" => original with { CapturedAt = Now.AddMinutes(1) },
            "future-issue" => original with { IssuedAt = Now.AddMinutes(1) },
            "expired" => original with { ExpiresAt = Now },
            "long-lived" => original with { ExpiresAt = Now.AddHours(1) },
            _ => original with { CapturedAt = default }
        };

        AssertUnknown(await Assess(Sign(invalid)));
    }

    [Fact]
    public async Task Key_is_provisioned_outside_payload_and_tampering_is_rejected()
    {
        SignedRuntimeObservationEnvelope signed = Sign(Proof());
        byte[] payload = JsonSerializer.SerializeToUtf8Bytes(Proof() with { CapturedAt = Now.AddMinutes(-3) });
        AssertUnknown(await Assess(signed with { Payload = payload }));
        AssertUnknown(await Assess(signed with { KeyId = "unregistered" }));
        AssertUnknown(await Assess(Sign(Proof() with { KeyId = "other-collector" })));

        using ECDsa impostor = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        keys.PublicKey = impostor.ExportSubjectPublicKeyInfo();
        AssertUnknown(await Assess(signed));
        keys.PublicKey = null;
        AssertUnknown(await Assess(signed));
    }

    [Fact]
    public async Task Malformed_or_wrong_kind_proofs_are_unknown_even_when_signed()
    {
        byte[] json = JsonSerializer.SerializeToUtf8Bytes(Proof());
        byte[] duplicate = Encoding.UTF8.GetBytes("{\"SchemaVersion\":1," + Encoding.UTF8.GetString(json)[1..]);
        byte[] mixedKind = Encoding.UTF8.GetBytes("{\"Batch\":{}," + Encoding.UTF8.GetString(json)[1..]);
        AssertUnknown(await Assess(SignBytes(duplicate)));
        AssertUnknown(await Assess(SignBytes(mixedKind)));
        AssertUnknown(await Assess(SignBytes("invalid"u8.ToArray())));
        AssertUnknown(await Assess(Sign(Proof() with { Kind = "runtime-version" })));
        AssertUnknown(await Assess(Sign(Proof() with { SchemaVersion = 2 })));
        AssertUnknown(await Assess(Sign(Proof() with { TrustAnchors = null! })));
    }

    [Fact]
    public async Task Signed_observation_is_not_a_verdict_about_a_different_leaf()
    {
        SignedRuntimeObservationEnvelope signed = Sign(Proof());
        RuntimeCertificateEvidenceAssessment result = await verifier.AssessAsync(HostScope(), Request, Fingerprint(root), signed);

        AssertUnknown(result);
    }

    [Fact]
    public async Task Provenance_does_not_override_distrust_or_supply_missing_revocation_evidence()
    {
        RuntimeCertificateEvidenceAssessment incomplete = await Assess(Sign(Proof() with
        {
            RevocationPolicy = RuntimeRevocationPolicy.Required
        }));
        Assert.Equal(RuntimeCertificateTrust.Unknown, incomplete.Trust);
        Assert.Equal(RuntimeCertificateTrustReason.RevocationEvidenceUnavailable, incomplete.PathAssessment?.Reason);
        Assert.NotNull(incomplete.EvidenceReference);

        RuntimeCertificateEvidenceAssessment denied = await Assess(Sign(Proof() with
        {
            DistrustedSha256 = [Fingerprint(root)]
        }));
        Assert.Equal(RuntimeCertificateTrust.Distrusted, denied.Trust);
        Assert.Equal(CertificateTimeValidity.Current, denied.PathAssessment?.LeafValidity);
    }

    [Fact]
    public async Task Key_lookup_permission_or_transport_failure_returns_unknown_and_cancellation_propagates()
    {
        SignedRuntimeObservationEnvelope signed = Sign(Proof());
        keys.Error = new UnauthorizedAccessException();
        AssertUnknown(await Assess(signed));
        keys.Error = new IOException();
        AssertUnknown(await Assess(signed));

        using CancellationTokenSource cancellation = new();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            verifier.AssessAsync(HostScope(), Request, Fingerprint(leaf), signed, cancellation.Token));
    }

    private RuntimeCertificateAttestation Proof() => new(1, RuntimeCertificateEvidenceVerifier.AttestationKind,
        KeyId, Request, Now.AddMinutes(-1), Now.AddMinutes(5), Now.AddMinutes(-2),
        Encode(leaf), [Encode(root)], [], [], RuntimeRevocationPolicy.NotRequired);

    private SignedRuntimeObservationEnvelope Sign(RuntimeCertificateAttestation proof) =>
        SignBytes(JsonSerializer.SerializeToUtf8Bytes(proof));

    private SignedRuntimeObservationEnvelope SignBytes(byte[] payload) => new(KeyId, payload,
        collector.SignData(payload, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation));

    private Task<RuntimeCertificateEvidenceAssessment> Assess(SignedRuntimeObservationEnvelope? signed) =>
        verifier.AssessAsync(HostScope(), Request, Fingerprint(leaf), signed);

    private static ScopeContext HostScope() => new()
    {
        TenantId = Request.TenantId,
        WorkspaceId = Request.WorkspaceId,
        ProjectId = Request.ProjectId
    };

    private static void AssertUnknown(RuntimeCertificateEvidenceAssessment result)
    {
        Assert.Equal(RuntimeCertificateTrust.Unknown, result.Trust);
        Assert.Null(result.PathAssessment);
        Assert.Null(result.CollectorKeyId);
        Assert.Null(result.EvidenceReference);
    }

    private static string Fingerprint(X509Certificate2 certificate) => Convert.ToHexString(SHA256.HashData(certificate.RawData));
    private static string Encode(X509Certificate2 certificate) => Convert.ToBase64String(certificate.RawData);

    public void Dispose()
    {
        collector.Dispose();
        leaf.Dispose();
        root.Dispose();
    }

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class KeySource(byte[] publicKey) : IRuntimeCertificateCollectorKeySource
    {
        public byte[]? PublicKey { get; set; } = publicKey;
        public Exception? Error { get; set; }
        public int Calls { get; private set; }
        public RuntimeCertificateObservationRequest? Request { get; private set; }
        public string? KeyId { get; private set; }

        public Task<byte[]?> ReadAuthorizedSigningKeyAsync(
            RuntimeCertificateObservationRequest request, string keyId, CancellationToken cancellationToken)
        {
            Calls++;
            Request = request;
            KeyId = keyId;
            if (Error is not null)
                throw Error;

            return Task.FromResult(request == RuntimeCertificateEvidenceVerifierTests.Request
                && keyId == RuntimeCertificateEvidenceVerifierTests.KeyId ? PublicKey : null);
        }
    }
}
