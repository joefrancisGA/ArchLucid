using System.Text.Json;

using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.Scoping;
using ArchLucid.Host.Core.Auth.Services;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace ArchLucid.Api.Security;

internal sealed class SignedSystemicRemediationReviewedCaptureSource(
    IConfiguration configuration,
    IHttpContextAccessor http) : ISystemicRemediationReviewedCaptureSpoolSource
{
    internal const string Section = "InfraEvidence:SystemicRemediationReviewedCapture";
    internal const string Purpose = "archlucid.infra-evidence.systemic-remediation-reviewed-capture";
    internal const string Suffix = ".systemic-remediation-capture.json";

    internal sealed record Attestation(
        string Purpose,
        int SchemaVersion,
        DateTimeOffset IssuedAt,
        IReadOnlyList<string> ActorKeys,
        string RunId,
        SystemicRemediationReviewedCaptureAttachment Attachment);

    public async Task<SystemicRemediationReviewedCaptureAttachment?> TryReadForRunAsync(
        ProjectScopeKey scope,
        string runId,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(runId))
        {
            return null;
        }

        string? actorKey = HttpActorContext.TryGetJwtActorId(http.HttpContext?.User);

        if (actorKey is null || !SignedReviewedOperationalPlanSource.TryBindDelegatedActor(http.HttpContext?.User, actorKey))
        {
            return null;
        }

        var verified = await SignedOperationalScopeSpool.ReadAsync(
                configuration,
                Section,
                Suffix,
                scope.TenantId,
                scope.WorkspaceId,
                scope.ProjectId,
                scope.ProjectId,
                cancellationToken)
            .ConfigureAwait(false);

        if (verified is null)
        {
            return null;
        }

        try
        {
            Attestation? proof = JsonSerializer.Deserialize<Attestation>(verified.Payload, SignedReviewedOperationalPlanSource.Wire);

            if (proof is not { Purpose: Purpose, SchemaVersion: 1, ActorKeys: { Count: > 0 and <= 64 },
                    Attachment: { } attachment }
                || proof.IssuedAt.Offset != TimeSpan.Zero
                || !proof.ActorKeys.Contains(actorKey, StringComparer.OrdinalIgnoreCase)
                || !string.Equals(proof.RunId, runId, StringComparison.Ordinal))
            {
                return null;
            }

            return attachment;
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }
}