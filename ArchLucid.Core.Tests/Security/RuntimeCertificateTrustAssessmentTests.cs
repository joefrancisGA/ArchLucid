using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

using ArchLucid.Core.Security;
using ArchLucid.Core.Time;

namespace ArchLucid.Core.Tests.Security;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class RuntimeCertificateTrustAssessmentTests
{
    private static readonly DateTimeOffset ObservedAt = new(2026, 5, 10, 12, 0, 0, TimeSpan.Zero);
    private static readonly RuntimeCertificateScope TlsScope =
        new(Guid.Parse("8bcfd2cb-f2b3-428e-9ca6-9df454da99b1"), "runtime-01", RuntimeCertificatePurpose.TlsServer);

    [Fact]
    public void Current_leaf_without_runtime_evidence_is_unknown()
    {
        using X509Certificate2 root = CreateRoot("A");
        using X509Certificate2 leaf = IssueLeaf(root, TlsScope.Purpose);

        RuntimeCertificateTrustResult result = RuntimeCertificateTrustAssessment.Evaluate(
            TlsScope, Encode(leaf), null, new DelegateTimeProvider(() => ObservedAt));

        Assert.Equal(CertificateTimeValidity.Current, result.LeafValidity);
        Assert.Equal(RuntimeCertificateTrust.Unknown, result.Trust);
        Assert.Equal(RuntimeCertificateTrustReason.MissingRuntimeEvidence, result.Reason);
        Assert.Equal(Sha256(leaf), result.LeafSha256);
        Assert.Empty(result.ChainSha256);
    }

    [Fact]
    public void Observed_root_trust_uses_the_capture_time_not_the_assessor_clock()
    {
        using X509Certificate2 root = CreateRoot("A");
        using X509Certificate2 leaf = IssueLeaf(root, TlsScope.Purpose);
        RuntimeCertificateTrustEvidence evidence = Evidence(TlsScope, root) with
        {
            ObservedAtUtc = ObservedAt.ToOffset(TimeSpan.FromHours(-7))
        };

        RuntimeCertificateTrustResult result = RuntimeCertificateTrustAssessment.Evaluate(
            TlsScope, Encode(leaf), evidence, new DelegateTimeProvider(() => ObservedAt.AddYears(5)));

        Assert.Equal(new[] { Sha256(leaf), Sha256(root) }, result.ChainSha256);
        Assert.Equal(RuntimeCertificateTrust.Trusted, result.Trust);
        Assert.Equal(RuntimeCertificateTrustReason.ObservedPathValidated, result.Reason);
        Assert.Equal(CertificateTimeValidity.Current, result.LeafValidity);
        Assert.Equal(ObservedAt, result.EvaluatedAtUtc);
        Assert.Equal(TimeSpan.Zero, result.EvaluatedAtUtc.Offset);
    }

    [Fact]
    public void An_observed_issuer_is_not_an_implicit_trust_anchor()
    {
        using X509Certificate2 root = CreateRoot("A");
        using X509Certificate2 leaf = IssueLeaf(root, TlsScope.Purpose);
        RuntimeCertificateTrustEvidence evidence = Evidence(TlsScope, root) with
        {
            TrustAnchors = [],
            Intermediates = [Encode(root)]
        };

        RuntimeCertificateTrustResult result = Assess(leaf, evidence);

        Assert.Equal(CertificateTimeValidity.Current, result.LeafValidity);
        Assert.Equal(RuntimeCertificateTrust.Unknown, result.Trust);
        Assert.Empty(result.ChainSha256);
    }

    [Fact]
    public void Cross_signed_path_uses_the_observed_alternate_root_and_exact_intermediate()
    {
        using X509Certificate2 rootA = CreateRoot("A");
        using X509Certificate2 rootB = CreateRoot("B");
        using X509Certificate2 crossSignedA = CrossSign(rootA, rootB);
        using X509Certificate2 leaf = IssueLeaf(rootA, TlsScope.Purpose);
        RuntimeCertificateTrustEvidence evidence = Evidence(TlsScope, rootB) with
        {
            TrustAnchors = [Encode(rootA), Encode(rootB)],
            Intermediates = [Encode(crossSignedA)],
            DistrustedSha256 = [Sha256(rootA)]
        };

        RuntimeCertificateTrustResult alternate = Assess(leaf, evidence);
        RuntimeCertificateTrustResult noCrossCertificate = Assess(leaf, evidence with
        {
            TrustAnchors = [Encode(rootB)],
            Intermediates = []
        });
        RuntimeCertificateTrustResult crossCertificateAsAnchor = Assess(leaf, evidence with
        {
            TrustAnchors = [Encode(crossSignedA)],
            Intermediates = []
        });

        Assert.Equal(RuntimeCertificateTrust.Trusted, alternate.Trust);
        Assert.Equal(new[] { Sha256(leaf), Sha256(crossSignedA), Sha256(rootB) }, alternate.ChainSha256);
        Assert.Equal(RuntimeCertificateTrust.Unknown, noCrossCertificate.Trust);
        Assert.Empty(noCrossCertificate.ChainSha256);
        Assert.Equal(RuntimeCertificateTrust.Unknown, crossCertificateAsAnchor.Trust);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void Explicit_distrust_applies_to_the_leaf_intermediate_or_anchor(int deniedIndex)
    {
        using X509Certificate2 rootA = CreateRoot("A");
        using X509Certificate2 rootB = CreateRoot("B");
        using X509Certificate2 crossSignedA = CrossSign(rootA, rootB);
        using X509Certificate2 leaf = IssueLeaf(rootA, TlsScope.Purpose);
        string[] path = [Sha256(leaf), Sha256(crossSignedA), Sha256(rootB)];
        RuntimeCertificateTrustEvidence evidence = Evidence(TlsScope, rootB) with
        {
            Intermediates = [Encode(crossSignedA)],
            DistrustedSha256 = [path[deniedIndex].ToLowerInvariant()]
        };

        RuntimeCertificateTrustResult result = Assess(leaf, evidence);

        Assert.Equal(RuntimeCertificateTrust.Distrusted, result.Trust);
        Assert.Equal(RuntimeCertificateTrustReason.ExplicitDistrust, result.Reason);
        Assert.Equal(CertificateTimeValidity.Current, result.LeafValidity);
        if (deniedIndex != 0)
            Assert.Equal(path, result.ChainSha256);
    }

    [Theory]
    [InlineData(RuntimeRevocationPolicy.Unknown)]
    [InlineData(RuntimeRevocationPolicy.Required)]
    public void A_valid_path_does_not_substitute_for_unavailable_runtime_revocation_evidence(RuntimeRevocationPolicy policy)
    {
        using X509Certificate2 root = CreateRoot("A");
        using X509Certificate2 leaf = IssueLeaf(root, TlsScope.Purpose);

        RuntimeCertificateTrustResult result = Assess(leaf, Evidence(TlsScope, root) with { RevocationPolicy = policy });

        Assert.Equal(RuntimeCertificateTrust.Unknown, result.Trust);
        Assert.Equal(RuntimeCertificateTrustReason.RevocationEvidenceUnavailable, result.Reason);
        Assert.Equal(CertificateTimeValidity.Current, result.LeafValidity);
        Assert.Equal(new[] { Sha256(leaf), Sha256(root) }, result.ChainSha256);
    }

    [Fact]
    public void Foreign_tenant_runtime_and_purpose_evidence_are_not_reused_even_after_a_success()
    {
        using X509Certificate2 root = CreateRoot("A");
        using X509Certificate2 leaf = IssueLeaf(root, TlsScope.Purpose);
        RuntimeCertificateTrustEvidence evidence = Evidence(TlsScope, root);

        Assert.Equal(RuntimeCertificateTrust.Trusted, Assess(leaf, evidence).Trust);

        RuntimeCertificateScope[] otherScopes =
        [
            TlsScope with { TenantId = Guid.Parse("b98128e9-6d75-4efb-8e06-6760de25370c") },
            TlsScope with { RuntimeId = "runtime-02" },
            TlsScope with { Purpose = RuntimeCertificatePurpose.CodeSigning }
        ];
        foreach (RuntimeCertificateScope other in otherScopes)
        {
            DateTimeOffset localTime = ObservedAt.AddHours(3);
            RuntimeCertificateTrustResult result = RuntimeCertificateTrustAssessment.Evaluate(
                other, Encode(leaf), evidence, new DelegateTimeProvider(() => localTime));

            Assert.Equal(other, result.Scope);
            Assert.Equal(localTime, result.EvaluatedAtUtc);
            Assert.Equal(RuntimeCertificateTrust.Unknown, result.Trust);
            Assert.Equal(RuntimeCertificateTrustReason.MissingRuntimeEvidence, result.Reason);
            Assert.Empty(result.ChainSha256);

            RuntimeCertificateTrustResult foreignDeny = RuntimeCertificateTrustAssessment.Evaluate(
                other, Encode(leaf), evidence with { DistrustedSha256 = [Sha256(leaf)] },
                new DelegateTimeProvider(() => localTime));
            Assert.Equal(RuntimeCertificateTrust.Unknown, foreignDeny.Trust);
            Assert.Equal(RuntimeCertificateTrustReason.MissingRuntimeEvidence, foreignDeny.Reason);
        }
    }

    [Theory]
    [InlineData(RuntimeCertificatePurpose.TlsServer, RuntimeCertificatePurpose.CodeSigning)]
    [InlineData(RuntimeCertificatePurpose.CodeSigning, RuntimeCertificatePurpose.TlsServer)]
    public void Chain_policy_does_not_interchange_tls_and_code_signing(
        RuntimeCertificatePurpose leafPurpose, RuntimeCertificatePurpose otherPurpose)
    {
        using X509Certificate2 root = CreateRoot("A");
        using X509Certificate2 leaf = IssueLeaf(root, leafPurpose);

        Assert.Equal(RuntimeCertificateTrust.Trusted, Assess(leaf, Evidence(TlsScope with { Purpose = leafPurpose }, root)).Trust);
        RuntimeCertificateTrustResult wrongPurpose = Assess(leaf, Evidence(TlsScope with { Purpose = otherPurpose }, root));

        Assert.Equal(CertificateTimeValidity.Current, wrongPurpose.LeafValidity);
        Assert.Equal(RuntimeCertificateTrust.Unknown, wrongPurpose.Trust);
        Assert.Equal(RuntimeCertificateTrustReason.NoSupportedObservedPath, wrongPurpose.Reason);
        Assert.Empty(wrongPurpose.ChainSha256);
    }

    [Fact]
    public void Code_signing_eku_does_not_override_an_incompatible_key_usage()
    {
        using X509Certificate2 root = CreateRoot("A");
        RuntimeCertificateScope scope = TlsScope with { Purpose = RuntimeCertificatePurpose.CodeSigning };
        using X509Certificate2 leaf = IssueLeaf(root, scope.Purpose, X509KeyUsageFlags.KeyEncipherment);

        RuntimeCertificateTrustResult result = Assess(leaf, Evidence(scope, root));

        Assert.Equal(CertificateTimeValidity.Current, result.LeafValidity);
        Assert.Equal(RuntimeCertificateTrust.NotTrusted, result.Trust);
        Assert.Equal(RuntimeCertificateTrustReason.IncompatibleLeafKeyUsage, result.Reason);
    }

    [Theory]
    [InlineData(-2, CertificateTimeValidity.NotYetValid)]
    [InlineData(2, CertificateTimeValidity.Expired)]
    public void Explicit_anchor_cannot_make_an_out_of_window_leaf_valid(int offsetDays, CertificateTimeValidity expected)
    {
        using X509Certificate2 root = CreateRoot("A");
        using X509Certificate2 leaf = IssueLeaf(root, TlsScope.Purpose);

        RuntimeCertificateTrustResult result = Assess(leaf, Evidence(TlsScope, root) with
        {
            ObservedAtUtc = ObservedAt.AddDays(offsetDays)
        });

        Assert.Equal(expected, result.LeafValidity);
        Assert.Equal(RuntimeCertificateTrust.NotTrusted, result.Trust);
        Assert.Equal(RuntimeCertificateTrustReason.OutsideLeafValidityWindow, result.Reason);
        Assert.Empty(result.ChainSha256);
    }

    private static RuntimeCertificateTrustEvidence Evidence(RuntimeCertificateScope scope, X509Certificate2 root) =>
        new(scope, ObservedAt, [Encode(root)], [], [], RuntimeRevocationPolicy.NotRequired);

    private static RuntimeCertificateTrustResult Assess(X509Certificate2 leaf, RuntimeCertificateTrustEvidence evidence) =>
        RuntimeCertificateTrustAssessment.Evaluate(evidence.Scope, Encode(leaf), evidence);

    private static string Encode(X509Certificate2 certificate) => Convert.ToBase64String(certificate.RawData);
    private static string Sha256(X509Certificate2 certificate) => Convert.ToHexString(SHA256.HashData(certificate.RawData));

    private static X509Certificate2 CreateRoot(string name)
    {
        using RSA key = RSA.Create(2048);
        return CaRequest(new X500DistinguishedName($"CN=Offline test root {name}"), key)
            .CreateSelfSigned(ObservedAt.AddDays(-30), ObservedAt.AddDays(30));
    }

    private static X509Certificate2 CrossSign(X509Certificate2 subject, X509Certificate2 issuer)
    {
        using RSA key = subject.GetRSAPublicKey()!;
        return CaRequest(subject.SubjectName, key).Create(issuer, ObservedAt.AddDays(-10), ObservedAt.AddDays(10), [2]);
    }

    private static CertificateRequest CaRequest(X500DistinguishedName subject, RSA key)
    {
        CertificateRequest request = new(subject, key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign, true));
        return request;
    }

    private static X509Certificate2 IssueLeaf(
        X509Certificate2 issuer,
        RuntimeCertificatePurpose purpose,
        X509KeyUsageFlags keyUsage = X509KeyUsageFlags.DigitalSignature)
    {
        using RSA key = RSA.Create(2048);
        CertificateRequest request = new("CN=offline-test.example", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(keyUsage, true));
        OidCollection uses = [new Oid(purpose == RuntimeCertificatePurpose.TlsServer ? "1.3.6.1.5.5.7.3.1" : "1.3.6.1.5.5.7.3.3")];
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(uses, true));
        return request.Create(issuer, ObservedAt.AddDays(-1), ObservedAt.AddDays(1), [1]);
    }
}
