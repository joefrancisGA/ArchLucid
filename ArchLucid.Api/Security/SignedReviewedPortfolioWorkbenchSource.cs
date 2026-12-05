using System.Text.Json;

using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Core.Scoping;
using ArchLucid.Host.Core.Auth.Services;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace ArchLucid.Api.Security;

internal sealed class SignedReviewedPortfolioWorkbenchSource(IConfiguration configuration, IHttpContextAccessor http,
    TimeProvider clock) : IReviewedPortfolioWorkbenchSource
{
    internal const string Section = "InfraEvidence:ReviewedPortfolioWorkbench";
    internal const string Purpose = "archlucid.infra-evidence.reviewed-portfolio-workbench";
    internal const string Suffix = ".reviewed-portfolio.json";
    internal sealed record Attestation(string Purpose, int SchemaVersion, DateTimeOffset IssuedAt,
        IReadOnlyList<string> ActorKeys, ReviewedPortfolioWorkbenchInput Input);

    public async Task<ReviewedPortfolioWorkbenchInput?> ReadAsync(ProjectScopeKey scope, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var principal = http.HttpContext?.User;
        string? actorKey = HttpActorContext.TryGetJwtActorId(principal);
        if (actorKey is null || !SignedReviewedOperationalPlanSource.TryBindDelegatedActor(principal, actorKey))
            return null;

        // One explicitly selected current advisory per project. No request supplies a path, dossier or pin.
        var verified = await SignedOperationalScopeSpool.ReadAsync(configuration, Section, Suffix,
            scope.TenantId, scope.WorkspaceId, scope.ProjectId, scope.ProjectId, cancellationToken);
        if (verified is null)
            return null;

        try
        {
            var proof = JsonSerializer.Deserialize<Attestation>(verified.Payload, SignedReviewedOperationalPlanSource.Wire);
            var now = clock.GetUtcNow();
            if (proof is not { Purpose: Purpose, SchemaVersion: 1, ActorKeys: { Count: > 0 and <= 64 },
                Input: { Proposal.Binding.Scope: { } snapshot, Pin.Graph.Binding.Scope: { } pinned, Request: not null } input }
                || snapshot != pinned || snapshot.Project != scope
                || proof.IssuedAt.Offset != TimeSpan.Zero || input.ExpiresAt.Offset != TimeSpan.Zero
                || proof.IssuedAt > now || input.ExpiresAt <= now || input.ExpiresAt - proof.IssuedAt > TimeSpan.FromMinutes(30)
                || !proof.ActorKeys.Contains(actorKey, StringComparer.OrdinalIgnoreCase))
                return null;

            cancellationToken.ThrowIfCancellationRequested();
            return input with { AttestationDigest = verified.Digest };
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }
}
