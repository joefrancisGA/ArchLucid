using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace ArchLucid.Core.Security;

public enum RuntimeCertificatePurpose
{
    TlsServer = 1,
    CodeSigning
}

public enum RuntimeRevocationPolicy
{
    Unknown,
    NotRequired,
    Required
}

public enum RuntimeCertificateTrust
{
    Unknown,
    Trusted,
    Distrusted,
    NotTrusted
}

public enum RuntimeCertificateTrustReason
{
    MissingRuntimeEvidence,
    InvalidLeafCertificate,
    InvalidRuntimeEvidence,
    ExplicitDistrust,
    OutsideLeafValidityWindow,
    IncompatibleLeafKeyUsage,
    NoSupportedObservedPath,
    RevocationEvidenceUnavailable,
    ObservedPathValidated
}

/// <summary>A caller-authorized scope with an exact, tenant-unique runtime identifier.</summary>
public readonly record struct RuntimeCertificateScope(Guid TenantId, string RuntimeId, RuntimeCertificatePurpose Purpose);

/// <summary>
/// An already-authorized observation for one scope and instant. Certificate inputs are base64 X.509.
/// An empty distrust list means no explicit distrust was observed. Distrust entries identify exact
/// certificates by hex SHA-256 of DER. Only self-issued anchor candidates are supported.
/// </summary>
public sealed record RuntimeCertificateTrustEvidence(
    RuntimeCertificateScope Scope,
    DateTimeOffset ObservedAtUtc,
    IReadOnlyList<string> TrustAnchors,
    IReadOnlyList<string> Intermediates,
    IReadOnlyList<string> DistrustedSha256,
    RuntimeRevocationPolicy RevocationPolicy);

/// <summary>Chain fingerprints, when present, are ordered leaf to observed anchor.</summary>
public sealed record RuntimeCertificateTrustResult(
    RuntimeCertificateScope Scope,
    DateTimeOffset EvaluatedAtUtc,
    string? LeafSha256,
    CertificateTimeValidity LeafValidity,
    RuntimeCertificateTrust Trust,
    RuntimeCertificateTrustReason Reason,
    IReadOnlyList<string> ChainSha256);

/// <summary>
/// Reconstructs certificate path trust from one offline observation. Does not validate a TLS hostname,
/// a software signature, SAML pins, or the provenance or freshness of the supplied observation.
/// </summary>
public static class RuntimeCertificateTrustAssessment
{
    public static RuntimeCertificateTrustResult Evaluate(
        RuntimeCertificateScope scope,
        string? leafCertificate,
        RuntimeCertificateTrustEvidence? evidence,
        TimeProvider? timeProvider = null)
    {
        string? purposeOid = scope.Purpose switch
        {
            RuntimeCertificatePurpose.TlsServer => "1.3.6.1.5.5.7.3.1",
            RuntimeCertificatePurpose.CodeSigning => "1.3.6.1.5.5.7.3.3",
            _ => null
        };

        bool inScope = evidence is not null && scope == evidence.Scope
            && scope.TenantId != Guid.Empty && !string.IsNullOrWhiteSpace(scope.RuntimeId) && purposeOid is not null;
        DateTimeOffset atUtc = inScope
            ? evidence!.ObservedAtUtc.ToUniversalTime()
            : (timeProvider ?? TimeProvider.System).GetUtcNow();
        CertificateTimeValidity validity = CertificateTimeValidity.Unknown;
        string? leafSha256 = null;

        RuntimeCertificateTrustResult Result(
            RuntimeCertificateTrust trust, RuntimeCertificateTrustReason reason, string[]? path = null) =>
            new(scope, atUtc, leafSha256, validity, trust, reason, Array.AsReadOnly(path ?? []));

        using X509Certificate2? leaf = ReadCertificate(leafCertificate);
        if (leaf is null)
            return Result(RuntimeCertificateTrust.Unknown, RuntimeCertificateTrustReason.InvalidLeafCertificate);

        validity = CertificateInspection.GetTimeValidity(leaf, atUtc);
        leafSha256 = Fingerprint(leaf);
        if (!inScope)
            return Result(RuntimeCertificateTrust.Unknown, RuntimeCertificateTrustReason.MissingRuntimeEvidence);

        HashSet<string> denied = new(evidence!.DistrustedSha256, StringComparer.OrdinalIgnoreCase);
        if (denied.Contains(leafSha256))
            return Result(RuntimeCertificateTrust.Distrusted, RuntimeCertificateTrustReason.ExplicitDistrust);

        if (validity != CertificateTimeValidity.Current)
            return Result(RuntimeCertificateTrust.NotTrusted, RuntimeCertificateTrustReason.OutsideLeafValidityWindow);

        if (denied.Any(static sha => sha is null || sha.Length != 64 || !sha.All(Uri.IsHexDigit)))
            return Result(RuntimeCertificateTrust.Unknown, RuntimeCertificateTrustReason.InvalidRuntimeEvidence);

        Dictionary<string, X509Certificate2> anchors = new(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, X509Certificate2> intermediates = new(StringComparer.OrdinalIgnoreCase);
        try
        {
            X509KeyUsageFlags allowedUsage = scope.Purpose == RuntimeCertificatePurpose.CodeSigning
                ? X509KeyUsageFlags.DigitalSignature
                : X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment | X509KeyUsageFlags.KeyAgreement;
            if (leaf.Extensions.OfType<X509KeyUsageExtension>().Any(usage => (usage.KeyUsages & allowedUsage) == 0))
                return Result(RuntimeCertificateTrust.NotTrusted, RuntimeCertificateTrustReason.IncompatibleLeafKeyUsage);

            if (!LoadEvidence(evidence.TrustAnchors, anchors) || !LoadEvidence(evidence.Intermediates, intermediates))
                return Result(RuntimeCertificateTrust.Unknown, RuntimeCertificateTrustReason.InvalidRuntimeEvidence);

            string[]? path = FindPath(leaf, anchors, intermediates, purposeOid!, atUtc, denied);
            if (path is not null)
            {
                // The assessor's own OS revocation cache is not evidence about this runtime.
                return evidence.RevocationPolicy == RuntimeRevocationPolicy.NotRequired
                    ? Result(RuntimeCertificateTrust.Trusted, RuntimeCertificateTrustReason.ObservedPathValidated, path)
                    : Result(RuntimeCertificateTrust.Unknown, RuntimeCertificateTrustReason.RevocationEvidenceUnavailable, path);
            }

            // Explicit distrust applies to a certificate on a supported path, not an unrelated
            // cert in the observation. A path without denied certificates already had priority.
            if (denied.Overlaps(anchors.Keys) || denied.Overlaps(intermediates.Keys))
            {
                path = FindPath(leaf, anchors, intermediates, purposeOid!, atUtc, excluded: null);
                if (path is not null && path.Any(denied.Contains))
                    return Result(RuntimeCertificateTrust.Distrusted, RuntimeCertificateTrustReason.ExplicitDistrust, path);
            }

            return Result(RuntimeCertificateTrust.Unknown, RuntimeCertificateTrustReason.NoSupportedObservedPath);
        }
        catch (Exception exception) when (exception is CryptographicException or PlatformNotSupportedException)
        {
            return Result(RuntimeCertificateTrust.Unknown, RuntimeCertificateTrustReason.NoSupportedObservedPath);
        }
        finally
        {
            foreach (X509Certificate2 certificate in anchors.Values.Concat(intermediates.Values))
                certificate.Dispose();
        }
    }

    private static string[]? FindPath(
        X509Certificate2 leaf,
        Dictionary<string, X509Certificate2> anchors,
        Dictionary<string, X509Certificate2> intermediates,
        string purposeOid,
        DateTimeOffset atUtc,
        HashSet<string>? excluded)
    {
        foreach ((string rootSha, X509Certificate2 root) in anchors)
        {
            // A cross-certificate is issuer evidence, not itself a root.
            if (excluded?.Contains(rootSha) == true ||
                !root.SubjectName.RawData.AsSpan().SequenceEqual(root.IssuerName.RawData))
                continue;

            using X509Chain chain = new();
            X509ChainPolicy policy = chain.ChainPolicy;
            policy.TrustMode = X509ChainTrustMode.CustomRootTrust;
            policy.DisableCertificateDownloads = true;
            policy.RevocationMode = X509RevocationMode.NoCheck;
            policy.VerificationFlags = X509VerificationFlags.NoFlag;
            policy.VerificationTime = atUtc.UtcDateTime;
            policy.ApplicationPolicy.Add(new Oid(purposeOid));
            policy.CustomTrustStore.Add(root);
            foreach ((string sha, X509Certificate2 intermediate) in intermediates)
            {
                if (excluded?.Contains(sha) != true)
                    policy.ExtraStore.Add(intermediate);
            }

            if (!chain.Build(leaf))
                continue;

            string[] path = chain.ChainElements.Select(static element => Fingerprint(element.Certificate)).ToArray();
            // ExtraStore is additive. Do not accept any native-cache intermediate that was not
            // observed in this scope, or substitute a different cross-signed certificate.
            if (path.Length > 0 && path[^1] == rootSha &&
                path.Skip(1).SkipLast(1).All(intermediates.ContainsKey) &&
                (excluded is null || !path.Any(excluded.Contains)))
                return path;
        }

        return null;
    }

    private static bool LoadEvidence(IReadOnlyList<string> encoded, Dictionary<string, X509Certificate2> certificates)
    {
        foreach (string value in encoded)
        {
            X509Certificate2? certificate = ReadCertificate(value);
            if (certificate is null)
                return false;

            if (!certificates.TryAdd(Fingerprint(certificate), certificate))
                certificate.Dispose();
        }

        return true;
    }

    private static X509Certificate2? ReadCertificate(string? encoded)
    {
        if (string.IsNullOrWhiteSpace(encoded))
            return null;

        try
        {
            return CertificateInspection.LoadBase64Certificate(encoded);
        }
        catch (Exception exception) when (exception is FormatException or CryptographicException)
        {
            return null;
        }
    }

    private static string Fingerprint(X509Certificate2 certificate) =>
        certificate.GetCertHashString(HashAlgorithmName.SHA256);
}
