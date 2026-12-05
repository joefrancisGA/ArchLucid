using System.Text.Json;
using System.Text.Json.Serialization;

using ArchLucid.Application.OperationalDependencies;

using Microsoft.Extensions.Configuration;

namespace ArchLucid.Api.Security;

internal sealed record OperationalDnsCoverageAttestation(string Purpose, int SchemaVersion, OperationalDnsCoverageReceipt Receipt);

/// <summary>Authenticates observations from an independently provisioned DNS configuration observer.</summary>
internal sealed class SignedOperationalDnsCoverageSource(IConfiguration configuration) : IOperationalDnsCoverageReceiptSource
{
    internal const string Section = "SecureNow:OperationalDnsCoverageEvidence";
    internal const string Purpose = "archlucid.securenow.operational-dns-coverage";
    internal const string Suffix = ".dns-coverage.json";

    private static readonly JsonSerializerOptions Wire = new()
    {
        AllowDuplicateProperties = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    public async Task<OperationalDnsCoverageReceipt?> ReadAsync(OperationalDnsCoverageContext context, CancellationToken cancellationToken)
    {
        var scope = context.Scope;
        var verified = await SignedOperationalScopeSpool.ReadAsync(configuration, Section, Suffix,
            scope.TenantId, scope.WorkspaceId, scope.ProjectId, context.Source.SnapshotId, cancellationToken);
        if (verified is null)
            return null;

        try
        {
            var proof = JsonSerializer.Deserialize<OperationalDnsCoverageAttestation>(verified.Payload, Wire);
            if (proof is not { Purpose: Purpose, SchemaVersion: 1, Receipt: { } receipt } || receipt.Context != context
                || string.IsNullOrWhiteSpace(receipt.EvidenceId))
                return null;

            cancellationToken.ThrowIfCancellationRequested();
            return receipt with { EvidenceId = $"signed-dns-coverage:sha256:{verified.Digest}" };
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            return null;
        }
    }
}
