using System.Security.Cryptography;
using System.Text.Json;

using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Core.AzureExtractor;
using ArchLucid.Core.InfraEvidence;

using Microsoft.Extensions.Configuration;

namespace ArchLucid.Api.Security;

internal sealed record OperationalRouteEvidenceEnvelope(string KeyId, byte[] Payload, byte[] Signature);

// The trusted observer supplies effective checks and a client-side measurement for the expected flow.
// This is an administrator-provisioned spool format, not an API or inventory ingest contract.
internal sealed record OperationalRouteAttestation(
    string Purpose, int SchemaVersion, OperationalPrivateRouteReceiptContext Context, DateTimeOffset IssuedAt,
    DateTimeOffset ExpiresAt, AzurePrivateFlow Flow, AzurePrivateFlowMeasurement Measurement,
    string? ResolverZoneArmId, string? ResolverNetworkArmId, OperationalRouteChecks Checks);

internal sealed record OperationalRouteChecks(
    IReadOnlyDictionary<string, string> EndpointProperties, IReadOnlyList<string> EndpointIps, IReadOnlyList<string> DnsAnswers,
    bool CustomDns, bool ForwardingComplete, IReadOnlyList<AzurePrivateDnsForwardingRule>? ForwardingRules,
    IReadOnlyList<string>? TrustedPrivateResolvers, IReadOnlyList<AzureInventoryRouteTableRoute> EffectiveRoutes,
    bool RoutesComplete, IReadOnlyDictionary<string, AzureInventoryReachabilityResourceProperties> NetworkResources,
    IReadOnlyList<AzurePrivateFlowNsgRules> Nsgs, bool NsgScopeComplete);

/// <summary>Reads a bounded, independently signed route receipt from a dedicated administrator-controlled spool.</summary>
internal sealed class SignedOperationalRouteEvidenceSource(IConfiguration configuration, TimeProvider clock)
    : IOperationalPrivateRouteReceiptSource
{
    internal const string SectionPath = "SecureNow:OperationalRouteEvidence";
    internal const string Purpose = "archlucid.securenow.operational-private-route";
    private const int MaxEnvelopeBytes = 384 * 1024;
    private const int MaxPayloadBytes = 256 * 1024;
    private const string P256Oid = "1.2.840.10045.3.1.7";

    public async Task<OperationalPrivateRouteReceipt?> ReadAsync(OperationalPrivateRouteReceiptContext context,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (context.TenantId == Guid.Empty || context.WorkspaceId == Guid.Empty || context.ProjectId == Guid.Empty
            || context.SnapshotId == Guid.Empty || string.IsNullOrWhiteSpace(context.SnapshotVersion))
            return null;

        IConfigurationSection feature = configuration.GetSection(SectionPath);
        IConfigurationSection project = feature.GetSection($"Scopes:{context.TenantId:N}:{context.WorkspaceId:N}:{context.ProjectId:N}");
        string? root = feature["SpoolRoot"];
        string? keyId = project["KeyId"];
        string? publicKey = project["PublicKeyBase64"];
        if (!Enabled(feature) || !Enabled(project) || string.IsNullOrWhiteSpace(root) || !Path.IsPathFullyQualified(root)
            || publicKey is not { Length: > 0 and <= 684 } || keyId is not { Length: > 0 and <= 128 }
            || !keyId.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.'))
            return null;

        try
        {
            string path = Path.Combine(Path.GetFullPath(root), context.TenantId.ToString("N"), context.WorkspaceId.ToString("N"),
                context.ProjectId.ToString("N"), context.SnapshotId.ToString("N") + ".json");
            if (!RuntimeTelemetrySpoolPath.IsRegularFileUnderPlainDirectories(path))
                return null;

            await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 8192,
                FileOptions.Asynchronous | FileOptions.SequentialScan);
            if (stream.Length is <= 0 or > MaxEnvelopeBytes)
                return null;

            using var buffer = new MemoryStream();
            byte[] chunk = new byte[8192];
            int read;
            while ((read = await stream.ReadAsync(chunk.AsMemory(), cancellationToken)) != 0)
            {
                if (buffer.Length + read > MaxEnvelopeBytes)
                    return null;
                buffer.Write(chunk, 0, read);
            }

            if (!RuntimeTelemetrySpoolPath.IsRegularFileUnderPlainDirectories(path))
                return null;
            var envelope = JsonSerializer.Deserialize<OperationalRouteEvidenceEnvelope>(buffer.ToArray());
            if (envelope is null || envelope.KeyId != keyId || envelope.Payload is not { Length: > 0 and <= MaxPayloadBytes }
                || envelope.Signature is not { Length: 64 } || !Verify(publicKey, envelope.Payload, envelope.Signature))
                return null;

            // Do not interpret the payload before authenticating the exact bytes.
            var attestation = JsonSerializer.Deserialize<OperationalRouteAttestation>(envelope.Payload);
            DateTimeOffset now = clock.GetUtcNow();
            if (!Valid(attestation, context, now))
                return null;

            var proof = attestation!;
            var checks = proof.Checks;
            var verdict = AzurePrivateFlowVerification.Evaluate(proof.Flow, checks.EndpointProperties, checks.EndpointIps, checks.DnsAnswers,
                checks.CustomDns, checks.ForwardingComplete, checks.ForwardingRules, checks.TrustedPrivateResolvers,
                checks.EffectiveRoutes, checks.RoutesComplete, checks.NetworkResources, checks.Nsgs, checks.NsgScopeComplete,
                proof.Measurement, now, OperationalRouteEvidenceReader.MaximumObservationAge);
            if (verdict != AzurePrivateConnectivityState.Verified || !Enabled(feature) || !Enabled(project)
                || project["KeyId"] != keyId || project["PublicKeyBase64"] != publicKey || feature["SpoolRoot"] != root
                || proof.ExpiresAt <= clock.GetUtcNow())
                return null;

            cancellationToken.ThrowIfCancellationRequested();
            string id = "signed-private-route:sha256:" + Convert.ToHexStringLower(SHA256.HashData(envelope.Payload));
            return new OperationalPrivateRouteReceipt(context, proof.Flow, proof.Measurement.ObservedAt,
                proof.ResolverZoneArmId, proof.ResolverNetworkArmId, id);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException
            or CryptographicException or ArgumentException or FormatException or NotSupportedException)
        {
            return null;
        }
    }

    private static bool Valid(OperationalRouteAttestation? proof, OperationalPrivateRouteReceiptContext context, DateTimeOffset now)
    {
        if (proof is not { SchemaVersion: 1, Purpose: Purpose, Flow: { } flow, Measurement: { Flow: not null } measurement,
                Checks: { } checks } || proof.Context != context
            || proof.IssuedAt > now || proof.ExpiresAt <= now || proof.ExpiresAt <= proof.IssuedAt
            || proof.ExpiresAt - proof.IssuedAt > OperationalRouteEvidenceReader.MaximumObservationAge
            || measurement.ObservedAt > proof.IssuedAt || flow.TenantId != context.TenantId || flow.SnapshotId != context.SnapshotId
            || string.IsNullOrEmpty(flow.TargetArmId) || string.IsNullOrEmpty(flow.Hostname)
            || string.IsNullOrEmpty(flow.EndpointArmId)
            || flow.DestinationPort != 443 || !string.Equals(flow.Protocol, "tcp", StringComparison.OrdinalIgnoreCase)
            || (proof.ResolverZoneArmId is null) != (proof.ResolverNetworkArmId is null)
            || checks.EndpointProperties is null || checks.EndpointIps is null || checks.DnsAnswers is null
            || checks.EffectiveRoutes is null || checks.NetworkResources is null || checks.Nsgs is null
            || checks.EffectiveRoutes.Any(route => route is null) || checks.NetworkResources.Values.Any(resource => resource is null)
            || checks.Nsgs.Any(nsg => nsg is null || nsg.Rules is null || nsg.Rules.Any(rule => rule is null))
            || (checks.ForwardingRules?.Any(rule => rule is null || rule.ResolverAddresses is null) ?? false))
            return false;

        string[] endpoint = ArmResourceIdNormalizer.Normalize(flow.EndpointArmId).Split('/');
        if (endpoint is not ["", "subscriptions", { Length: > 0 }, "resourcegroups", { Length: > 0 },
                "providers", "microsoft.network", "privateendpoints", { Length: > 0 }])
            return false;

        string[] storage = ArmResourceIdNormalizer.Normalize(flow.TargetArmId).Split('/');
        if (storage is not ["", "subscriptions", { Length: > 0 }, "resourcegroups", { Length: > 0 },
                "providers", "microsoft.storage", "storageaccounts", { Length: >= 3 and <= 24 }])
            return false;
        string account = storage[^1];
        return account.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c))
            && string.Equals(flow.Hostname.TrimEnd('.'), account + ".blob.core.windows.net", StringComparison.OrdinalIgnoreCase)
            && BindsBlobSubresource(checks.EndpointProperties, ArmResourceIdNormalizer.Normalize(flow.TargetArmId));
    }

    private static bool BindsBlobSubresource(IReadOnlyDictionary<string, string> endpointProperties, string target)
    {
        // The shared approval verifier covers the exact endpoint/target, but approvals may be
        // for a different Storage service on the same account. Require an unambiguous Blob binding.
        bool found = false;
        foreach (string key in new[] { "privateLinkServiceConnections", "manualPrivateLinkServiceConnections" })
        {
            if (!endpointProperties.TryGetValue(key, out string? json))
                continue;
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Array)
                return false;
            foreach (var connection in document.RootElement.EnumerateArray())
            {
                if (connection.ValueKind != JsonValueKind.Object || !connection.TryGetProperty("properties", out var properties)
                    || properties.ValueKind != JsonValueKind.Object || !properties.TryGetProperty("privateLinkServiceId", out var id)
                    || id.ValueKind != JsonValueKind.String)
                    return false;
                if (ArmResourceIdNormalizer.Normalize(id.GetString()!) != target)
                    continue;
                if (!properties.TryGetProperty("groupIds", out var groups) || groups.ValueKind != JsonValueKind.Array
                    || groups.GetArrayLength() != 1 || groups[0].ValueKind != JsonValueKind.String
                    || groups[0].GetString() != "blob")
                    return false;
                found = true;
            }
        }
        return found;
    }

    private static bool Enabled(IConfiguration configuration) =>
        bool.TryParse(configuration["Enabled"], out bool enabled) && enabled;

    internal static bool Verify(string encodedKey, byte[] payload, byte[] signature)
    {
        byte[] key = Convert.FromBase64String(encodedKey);
        if (key is not { Length: > 0 and <= 512 })
            return false;

        using var verifier = ECDsa.Create();
        verifier.ImportSubjectPublicKeyInfo(key, out int consumed);
        return consumed == key.Length && verifier.ExportParameters(false).Curve.Oid.Value == P256Oid
            && verifier.VerifyData(payload, signature, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
    }
}
