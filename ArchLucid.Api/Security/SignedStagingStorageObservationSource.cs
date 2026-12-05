using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.InfraEvidence.EvidenceContradictions;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Findings;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

using Reconciliation = ArchLucid.Application.InfraEvidence.EvidenceReconciliation.EvidenceReconciliation;

namespace ArchLucid.Api.Security;

/// <summary>Wire contract for the nominated, producer-attested storage observation. Not a public API payload.</summary>
internal sealed record StagingStorageObservationReceipt(string Purpose, int SchemaVersion, string CollectionPath,
    Guid TenantId, Guid WorkspaceId, Guid ProjectId, Guid RunId, Guid SnapshotId, Guid EvidenceArtifactId,
    string EvidenceFingerprint, Guid CloudResourceId, string AzureResourceId, string ObservationId, string ConfigurationVersion,
    bool? AllowBlobPublicAccess, bool PermissionVerified, bool CaptureComplete, DateTimeOffset ObservedAt,
    DateTimeOffset ApplicableFrom, DateTimeOffset ApplicableUntil, string? GraphPackageSha256 = null);

internal sealed class SignedStagingStorageObservationSource(IConfiguration configuration, IHostEnvironment environment,
    TimeProvider clock) : IAuthorityContradictionObservationSource
{
    internal const string Section = "Authority:StagingStorageObservation";
    internal const string GraphSection = Section + ":ResourceGraph";
    internal const string ArmSection = Section + ":ArmReadback";
    internal const string GraphPurpose = "archlucid.staging.storage.resource-graph.v1";
    internal const string ArmPurpose = "archlucid.staging.storage.arm-readback.v1";
    internal const string GraphPath = "AzureResourceGraph";
    internal const string ArmPath = "AzureResourceManagerDirect";
    internal const string GraphSuffix = ".storage-arg.json";
    internal const string ArmSuffix = ".storage-arm.json";

    private static readonly JsonSerializerOptions Wire = new()
    {
        AllowDuplicateProperties = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    internal static bool IsEnabled(IConfiguration config, IHostEnvironment host) =>
        host.IsStaging() && bool.TryParse(config[$"{Section}:Enabled"], out bool enabled) && enabled;

    public async Task<IReadOnlyList<EvidenceContradictionRetentionWorkItem>> ReadAsync(
        EvidenceContradictionReporter.EvidencePin expected, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var settings = configuration.GetSection(Section);
        var changed = configuration.GetReloadToken();
        string? nominatedRun = settings["RunId"];
        string? nominatedResource = settings["CloudResourceId"];
        string? account = settings["AzureResourceId"];
        string? packageDigest = settings["GraphPackageSha256"];
        if (!IsEnabled(configuration, environment) || expected?.Binding is not { Scope: { } scope } binding
            || expected.AssessmentId == Guid.Empty || scope.SnapshotId == Guid.Empty
            || expected.EvidenceArtifactId != scope.SnapshotId || !IsDigest(binding.EvidenceFingerprint)
            || !Guid.TryParseExact(nominatedRun, "D", out Guid run) || run != expected.AssessmentId
            || !Guid.TryParseExact(nominatedResource, "D", out Guid resource) || resource == Guid.Empty
            || account is null || !IsAccountId(account) || packageDigest is null || !IsDigest(packageDigest))
            return [];

        string coordinate = $"Scopes:{scope.TenantId:N}:{scope.WorkspaceId:N}:{scope.ProjectId:N}";
        string? graphKey = configuration[$"{GraphSection}:{coordinate}:PublicKeyBase64"];
        string? armKey = configuration[$"{ArmSection}:{coordinate}:PublicKeyBase64"];
        if (!DistinctSignerKeys(graphKey, armKey))
            return [];

        var graph = await SignedOperationalScopeSpool.ReadAsync(configuration, GraphSection, GraphSuffix, scope.TenantId,
            scope.WorkspaceId, scope.ProjectId, scope.SnapshotId, cancellationToken).ConfigureAwait(false);
        var arm = await SignedOperationalScopeSpool.ReadAsync(configuration, ArmSection, ArmSuffix, scope.TenantId,
            scope.WorkspaceId, scope.ProjectId, scope.SnapshotId, cancellationToken).ConfigureAwait(false);
        if (graph is null || arm is null || changed.HasChanged || !IsEnabled(configuration, environment)
            || settings["RunId"] != nominatedRun || settings["CloudResourceId"] != nominatedResource
            || settings["AzureResourceId"] != account || settings["GraphPackageSha256"] != packageDigest
            || configuration[$"{GraphSection}:{coordinate}:PublicKeyBase64"] != graphKey
            || configuration[$"{ArmSection}:{coordinate}:PublicKeyBase64"] != armKey)
            return [];

        try
        {
            DateTimeOffset now = clock.GetUtcNow();
            var indexed = Parse(graph, GraphPurpose, GraphPath, packageDigest, now);
            var direct = Parse(arm, ArmPurpose, ArmPath, null, now);
            if (indexed is null || direct is null || indexed.AllowBlobPublicAccess == direct.AllowBlobPublicAccess
                || string.Equals(indexed.ObservationId, direct.ObservationId, StringComparison.OrdinalIgnoreCase)
                || indexed.ConfigurationVersion != direct.ConfigurationVersion
                || (indexed.ObservedAt - direct.ObservedAt).Duration() > TimeSpan.FromSeconds(30))
                return [];

            cancellationToken.ThrowIfCancellationRequested();
            var query = AzureStagingStorageObservation.BindVerifiedReceipts(binding, resource, now);
            return [new(new(query, Reconciliation.Mode.Current),
                [Assertion(indexed, graph, AzureStagingStorageObservation.GraphSource),
                 Assertion(direct, arm, AzureStagingStorageObservation.ArmSource)],
                FindingSeverity.Error, ConsequenceMateriality.Significant, expected)];
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            return [];
        }

        StagingStorageObservationReceipt? Parse(SignedOperationalScopeSpool.Authenticated envelope, string purpose,
            string path, string? package, DateTimeOffset now)
        {
            if (envelope.Payload.Length > 8_192)
                return null;

            var receipt = JsonSerializer.Deserialize<StagingStorageObservationReceipt>(envelope.Payload, Wire);
            if (receipt is not { SchemaVersion: 1, CaptureComplete: true, PermissionVerified: true, AllowBlobPublicAccess: not null }
                || receipt.Purpose != purpose || receipt.CollectionPath != path || receipt.TenantId != scope.TenantId
                || receipt.WorkspaceId != scope.WorkspaceId || receipt.ProjectId != scope.ProjectId || receipt.RunId != run
                || receipt.SnapshotId != scope.SnapshotId || receipt.EvidenceArtifactId != expected.EvidenceArtifactId
                || !string.Equals(receipt.EvidenceFingerprint, binding.EvidenceFingerprint, StringComparison.Ordinal)
                || receipt.CloudResourceId != resource
                || !string.Equals(receipt.AzureResourceId, account, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(receipt.GraphPackageSha256, package, StringComparison.OrdinalIgnoreCase)
                || !IsToken(receipt.ObservationId) || !IsToken(receipt.ConfigurationVersion)
                || receipt.ObservedAt <= now - AzureStagingStorageObservation.ReceiptLifetime || receipt.ObservedAt > now
                || receipt.ApplicableFrom == default || receipt.ApplicableFrom > receipt.ObservedAt || receipt.ApplicableUntil <= now
                || receipt.ApplicableUntil - receipt.ApplicableFrom > AzureStagingStorageObservation.ReceiptLifetime)
                return null;

            return receipt;
        }

        Reconciliation.VersionedAssertion Assertion(StagingStorageObservationReceipt receipt,
            SignedOperationalScopeSpool.Authenticated envelope, string source) =>
            new(new(binding, resource, account, AzureStagingStorageObservation.Claim, source,
                AzureStagingStorageObservation.Schema, ProvenanceKind.ObservedFact, $"signed-storage:sha256:{envelope.Digest}",
                [], new(ScopedEvidenceAssertions.ValueKind.Boolean, receipt.AllowBlobPublicAccess is true ? "true" : "false"),
                true, true, AnalyticalCapability.EvidenceStatus.Complete,
                receipt.ObservedAt, receipt.ApplicableFrom, receipt.ApplicableUntil), receipt.ConfigurationVersion);
    }

    private static bool IsToken(string? token) => token is { Length: > 0 and <= 128 }
        && token.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.' or ':');

    private static bool IsDigest(string? digest) => digest is { Length: 64 } && digest.All(Uri.IsHexDigit);

    private static bool IsAccountId(string? value) =>
        value is { Length: > 0 and <= 512 }
        && value.Split('/') is ["", var subscriptions, var subscription, var groups, var group, var providers,
            var provider, var kind, var account]
        && subscriptions.Equals("subscriptions", StringComparison.OrdinalIgnoreCase) && Guid.TryParseExact(subscription, "D", out _)
        && groups.Equals("resourceGroups", StringComparison.OrdinalIgnoreCase) && IsToken(group)
        && providers.Equals("providers", StringComparison.OrdinalIgnoreCase)
        && provider.Equals("Microsoft.Storage", StringComparison.OrdinalIgnoreCase)
        && kind.Equals("storageAccounts", StringComparison.OrdinalIgnoreCase)
        && account is { Length: >= 3 and <= 24 } && account.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c));

    private static bool DistinctSignerKeys(string? first, string? second)
    {
        if (first is not { Length: > 0 and <= 684 } || second is not { Length: > 0 and <= 684 })
            return false;

        try
        {
            using ECDsa graph = ECDsa.Create();
            using ECDsa arm = ECDsa.Create();
            byte[] graphKey = Convert.FromBase64String(first);
            byte[] armKey = Convert.FromBase64String(second);
            graph.ImportSubjectPublicKeyInfo(graphKey, out int graphBytes);
            arm.ImportSubjectPublicKeyInfo(armKey, out int armBytes);
            return graphBytes == graphKey.Length && armBytes == armKey.Length
                && !graph.ExportSubjectPublicKeyInfo().SequenceEqual(arm.ExportSubjectPublicKeyInfo());
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException or ArgumentException or NotSupportedException)
        {
            return false;
        }
    }
}

internal static class StagingStorageObservationRegistration
{
    internal static void AddStagingStorageObservation(this IServiceCollection services, IConfiguration configuration,
        IHostEnvironment environment)
    {
        if (!SignedStagingStorageObservationSource.IsEnabled(configuration, environment))
            return;

        services.Replace(ServiceDescriptor.Singleton<EvidenceAuthorityRegistry>(sp =>
            AzureEvidenceAuthorityPolicy.CreateWithStagingStorageObservation(sp.GetRequiredService<AnalyticalCapabilityRegistry>())));
        services.AddScoped<IAuthorityContradictionObservationSource, SignedStagingStorageObservationSource>();
    }
}
