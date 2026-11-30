using System.Security.Cryptography;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>Verifies the shared runtime attestation wire signature against a provisioned public key.</summary>
internal static class RuntimeAttestationSignature
{
    internal static bool Verify(byte[]? publicKey, byte[] payload, byte[] signature)
    {
        if (publicKey is not { Length: > 0 and <= 512 } || signature is not { Length: 64 })
            return false;

        using ECDsa verifier = ECDsa.Create();
        verifier.ImportSubjectPublicKeyInfo(publicKey, out int bytesRead);
        return bytesRead == publicKey.Length
            && verifier.ExportParameters(false).Curve.Oid.Value == "1.2.840.10045.3.1.7"
            && verifier.VerifyData(payload, signature, HashAlgorithmName.SHA256,
                DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
    }
}
