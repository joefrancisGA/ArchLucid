using System.Text.Json;

using ArchLucid.Application.OperationalDependencies;

using Microsoft.Extensions.Configuration;

namespace ArchLucid.Api.Security;

internal sealed record OperationalRouteSetAttestation(string Purpose, int SchemaVersion, DateTimeOffset IssuedAt,
    OperationalRouteSetReceipt Receipt);

/// <summary>Opt-in signed observations from an independently provisioned route-set observer.</summary>
internal sealed class SignedOperationalRouteSetSource(IConfiguration configuration, TimeProvider clock)
    : IOperationalRouteSetReceiptSource
{
    internal const string SectionPath = "SecureNow:OperationalRouteSetEvidence";
    internal const string Purpose = "archlucid.securenow.operational-route-set";

    public async Task<OperationalRouteSetReceipt?> ReadAsync(OperationalPrivateRouteReceiptContext context, CancellationToken ct)
    {
        var verified = await SignedOperationalScopeSpool.ReadAsync(configuration, SectionPath, ".route-set.json",
            context.TenantId, context.WorkspaceId, context.ProjectId, context.SnapshotId, ct);
        if (verified is null)
            return null;

        try
        {
            var proof = JsonSerializer.Deserialize<OperationalRouteSetAttestation>(verified.Payload);
            var now = clock.GetUtcNow();
            if (proof is not { Purpose: Purpose, SchemaVersion: 1, Receipt: { } receipt }
                || receipt.Context != context || receipt.ObservedAt > proof.IssuedAt || proof.IssuedAt > now
                || receipt.ExpiresAt <= now || receipt.ExpiresAt - receipt.ObservedAt > OperationalRouteEvidenceReader.MaximumObservationAge
                || receipt.FromUtc >= receipt.ToUtc || receipt.ObservedAt < receipt.FromUtc || receipt.ObservedAt > receipt.ToUtc
                || receipt.Observations is not { Count: > 0 and <= 32 }
                || receipt.Observations.Any(o => o is null || o.EvidenceId is not { Length: > 0 and <= 256 }
                    || o.EvidenceId.Any(char.IsControl) || !o.PublicRouteObserved && !o.IndependentPrivateRouteObserved
                    || o.LinkId is null && o.SelectedResolverExcluded))
                return null;

            ct.ThrowIfCancellationRequested();
            return receipt with
            {
                Observations = receipt.Observations.Select((o, position) => o with
                {
                    EvidenceId = $"signed-route-set:sha256:{verified.Digest}/{position}",
                }).ToArray(),
            };
        }
        catch (JsonException)
        {
            return null;
        }
        catch (NotSupportedException)
        {
            return null;
        }
    }
}
