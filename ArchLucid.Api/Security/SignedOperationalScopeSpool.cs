using System.Security.Cryptography;
using System.Text.Json;

using Microsoft.Extensions.Configuration;

namespace ArchLucid.Api.Security;

/// <summary>A bounded read from an administrator-owned, purpose-specific spool. No caller-provided paths.</summary>
internal static class SignedOperationalScopeSpool
{
    private const int MaximumEnvelopeBytes = 384 * 1024;
    private const int MaximumPayloadBytes = 256 * 1024;

    internal sealed record Authenticated(byte[] Payload, string Digest);

    internal static async Task<Authenticated?> ReadAsync(IConfiguration configuration, string section, string fileSuffix,
        Guid tenant, Guid workspace, Guid projectId, Guid snapshot, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (tenant == Guid.Empty || workspace == Guid.Empty || projectId == Guid.Empty || snapshot == Guid.Empty)
            return null;

        var feature = configuration.GetSection(section);
        string key = $"Scopes:{tenant:N}:{workspace:N}:{projectId:N}";
        var project = feature.GetSection(key);
        string? root = feature["SpoolRoot"];
        string? keyId = project["KeyId"];
        string? publicKey = project["PublicKeyBase64"];
        if (!Enabled(feature) || !Enabled(project) || string.IsNullOrWhiteSpace(root) || !Path.IsPathFullyQualified(root)
            || keyId is not { Length: > 0 and <= 128 } || !keyId.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.')
            || publicKey is not { Length: > 0 and <= 684 })
            return null;

        try
        {
            // A private-flow key must not authorize alternative-route or continuity attestations.
            foreach (string other in new[] { SignedOperationalRouteEvidenceSource.SectionPath,
                "SecureNow:OperationalRouteSetEvidence", "SecureNow:OperationalContinuityEvidence",
                SignedOperationalDnsCoverageSource.Section })
            {
                if (other == section)
                    continue;

                string? otherKey = configuration.GetSection(other).GetSection(key)["PublicKeyBase64"];
                if (otherKey is { Length: > 0 and <= 684 } &&
                    Convert.FromBase64String(publicKey).SequenceEqual(Convert.FromBase64String(otherKey)))
                    return null;
            }

            string path = Path.Combine(Path.GetFullPath(root), tenant.ToString("N"), workspace.ToString("N"),
                projectId.ToString("N"), snapshot.ToString("N") + fileSuffix);
            if (!RuntimeTelemetrySpoolPath.IsRegularFileUnderPlainDirectories(path))
                return null;

            await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 8192,
                FileOptions.Asynchronous | FileOptions.SequentialScan);
            long length = stream.Length;
            if (length is <= 0 or > MaximumEnvelopeBytes)
                return null;

            byte[] buffer = new byte[(int)length];
            await stream.ReadExactlyAsync(buffer, ct);
            if (await stream.ReadAsync(new byte[1].AsMemory(), ct) != 0
                || !RuntimeTelemetrySpoolPath.IsRegularFileUnderPlainDirectories(path))
                return null;

            var envelope = JsonSerializer.Deserialize<OperationalRouteEvidenceEnvelope>(buffer);
            if (envelope is null || envelope.KeyId != keyId || envelope.Payload is not { Length: > 0 and <= MaximumPayloadBytes }
                || envelope.Signature is not { Length: 64 }
                || !SignedOperationalRouteEvidenceSource.Verify(publicKey, envelope.Payload, envelope.Signature)
                || !Enabled(feature) || !Enabled(project) || feature["SpoolRoot"] != root
                || project["KeyId"] != keyId || project["PublicKeyBase64"] != publicKey)
                return null;

            ct.ThrowIfCancellationRequested();
            return new Authenticated(envelope.Payload, Convert.ToHexStringLower(SHA256.HashData(envelope.Payload)));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or CryptographicException
            or ArgumentException or FormatException or NotSupportedException)
        {
            return null;
        }
    }

    private static bool Enabled(IConfiguration configuration) =>
        bool.TryParse(configuration["Enabled"], out bool enabled) && enabled;
}
