using System.Security.Cryptography;
using System.Text.Json;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using Microsoft.Extensions.Configuration;

namespace ArchLucid.Api.Security;

// Catalog bytes are accepted only when digest-pinned in tenant runtime provisioning scope.
internal sealed class ProvisionedMaliciousDependencyCatalogSource(
    IConfiguration config, IRuntimeTelemetryReadAuthority authority, TimeProvider clock)
    : IVerifiedMaliciousDependencyCatalogSource
{
    public async Task<VerifiedDependencyCatalog?> ReadAsync(RuntimeObservationRequest request, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (!RuntimeTelemetryProvisioning.Enabled(config) || !await authority.CanReadAsync(request, ct))
            return null;
        IConfigurationSection section =
            RuntimeTelemetryProvisioning.Scope(config, request).GetSection("MaliciousDependencyCatalog");
        string? encoded = section["PayloadBase64"];
        string? digest = section["VerifiedSha256"];
        if (encoded is not { Length: > 0 and <= 1398104 } ||
            digest is not { Length: 64 } || !digest.All(Uri.IsHexDigit))
            return null;
        try
        {
            byte[] bytes = Convert.FromBase64String(encoded);
            if (bytes.Length is <= 0 or > 1048576)
                return null;
            byte[] hash = SHA256.HashData(bytes);
            if (!CryptographicOperations.FixedTimeEquals(hash, Convert.FromHexString(digest)))
                return null;
            VerifiedDependencyCatalog? catalog = JsonSerializer.Deserialize<VerifiedDependencyCatalog>(bytes);
            DateTimeOffset now = clock.GetUtcNow();
            if (catalog is null || string.IsNullOrWhiteSpace(catalog.EvidenceId) ||
                catalog.VerifiedAt > now || catalog.ValidUntil <= now || catalog.ValidUntil <= catalog.VerifiedAt ||
                catalog.Entries is not { Count: > 0 and <= 5000 } ||
                catalog.CompleteEcosystems is not { Count: > 0 and <= 64 } ||
                catalog.Entries.Any(entry => entry is null ||
                    string.IsNullOrWhiteSpace(entry.AdvisoryId) ||
                    entry.Source is not { IsAbsoluteUri: true } ||
                    entry.Source.Scheme != Uri.UriSchemeHttps ||
                    entry.VerifiedAt > catalog.VerifiedAt || entry.ValidUntil <= entry.VerifiedAt))
                return null;
            if (!await authority.CanReadAsync(request, ct) ||
                !string.Equals(section["VerifiedSha256"], digest, StringComparison.Ordinal) ||
                !string.Equals(section["PayloadBase64"], encoded, StringComparison.Ordinal) ||
                catalog.ValidUntil <= clock.GetUtcNow())
                return null;
            ct.ThrowIfCancellationRequested();
            return catalog with { EvidenceId = "malicious-dependency-catalog:sha256:" + Convert.ToHexString(hash) };
        }
        catch (Exception ex) when (ex is FormatException or JsonException or CryptographicException)
        {
            return null;
        }
    }
}
