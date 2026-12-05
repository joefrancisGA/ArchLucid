using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;

using ArchLucid.Application.InfraEvidence.RemediationInstances;
using ArchLucid.Core.Scoping;
using ArchLucid.Host.Core.Auth.Services;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

using static ArchLucid.Application.InfraEvidence.RemediationPortfolio.OperationalPlanPreflight;

namespace ArchLucid.Api.Security;

internal sealed record ReviewedOperationalPlanGrant(string ActorKey, OperationalPlanReviewIntent Intent);

internal sealed record ReviewedOperationalPlanAttestation(string Purpose, int SchemaVersion, DateTimeOffset IssuedAt,
    DateTimeOffset ExpiresAt, AuthorityPin Pin, Dossier Dossier, IReadOnlyList<ReviewedOperationalPlanGrant> Grants);

/// <summary>Consumes an independently signed current dossier and ordinary human grants for one exact plan.</summary>
internal sealed class SignedReviewedOperationalPlanSource(
    IConfiguration configuration, IHttpContextAccessor http, TimeProvider clock) : IReviewedOperationalPlanSource
{
    internal const string Section = "InfraEvidence:ReviewedOperationalPlans";
    internal const string Purpose = "archlucid.infra-evidence.reviewed-operational-plan";
    internal const string FileSuffix = ".reviewed-plan.json";
    internal static readonly TimeSpan MaximumValidity = TimeSpan.FromMinutes(30);

    internal static JsonSerializerOptions Wire { get; } = new(JsonSerializerDefaults.Web)
    {
        AllowDuplicateProperties = false,
        PropertyNameCaseInsensitive = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { new SnapshotScopeConverter() },
    };

    public async Task<AuthorizedOperationalPlan?> ReadForActorAsync(ProjectScopeKey scope, Guid planId, string actorKey,
        OperationalPlanReviewIntent intent, EmergencyOperationalReview? emergency, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (planId == Guid.Empty || !IsOrdinaryIntent(intent) || emergency is not null
            || !TryBindDelegatedActor(http.HttpContext?.User, actorKey))
            return null;

        // The administrator-owned spool replaces or withdraws the current attestation in place.
        // The plan ID selects a bounded record, not an arbitrary path or a request-supplied dossier.
        var verified = await SignedOperationalScopeSpool.ReadAsync(configuration, Section, FileSuffix,
            scope.TenantId, scope.WorkspaceId, scope.ProjectId, planId, cancellationToken);
        if (verified is null)
            return null;

        try
        {
            var proof = JsonSerializer.Deserialize<ReviewedOperationalPlanAttestation>(verified.Payload, Wire);
            DateTimeOffset now = clock.GetUtcNow();
            if (proof is not { Purpose: Purpose, SchemaVersion: 1, Pin: { Scope: { } scopePin } pin, Dossier: { } dossier }
                || pin.PlanId != planId || scopePin.Project != scope
                || proof.IssuedAt.Offset != TimeSpan.Zero || proof.ExpiresAt.Offset != TimeSpan.Zero
                || proof.IssuedAt > now || proof.ExpiresAt <= now || proof.ExpiresAt - proof.IssuedAt > MaximumValidity
                || proof.Grants is not { Count: > 0 and <= 64 }
                || proof.Grants.Any(grant => grant is null || !IsActorKey(grant.ActorKey) || !IsOrdinaryIntent(grant.Intent))
                || !proof.Grants.Any(grant => grant.Intent == intent
                    && string.Equals(grant.ActorKey, actorKey, StringComparison.OrdinalIgnoreCase))
                || Capture(dossier) is not { } capture || capture.Pin != pin)
                return null;

            cancellationToken.ThrowIfCancellationRequested();
            // The signed pin came from the issuer. Recomputing only checks the bytes against it.
            return new AuthorizedOperationalPlan(actorKey, intent, pin, capture.Dossier);
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }

    private static bool IsOrdinaryIntent(OperationalPlanReviewIntent intent) =>
        intent is OperationalPlanReviewIntent.Prepare or OperationalPlanReviewIntent.Inspect or OperationalPlanReviewIntent.Approve;

    internal static bool TryBindDelegatedActor(ClaimsPrincipal? principal, string actorKey)
    {
        if (!IsActorKey(actorKey) || principal?.Identity is not ClaimsIdentity { IsAuthenticated: true } identity
            || principal.Identities.Count(item => item.IsAuthenticated) != 1
            || identity.Claims.Any(claim => claim.Type == "idtyp" && string.Equals(claim.Value, "app", StringComparison.OrdinalIgnoreCase))
            || !identity.Claims.Any(claim => (claim.Type is "scp" or "http://schemas.microsoft.com/identity/claims/scope")
                && !string.IsNullOrWhiteSpace(claim.Value)))
            return false;

        string? authenticatedActor = HttpActorContext.TryGetJwtActorId(new ClaimsPrincipal(identity));
        return string.Equals(authenticatedActor, actorKey, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsActorKey(string? actorKey)
    {
        // Use the full provider-tenant and user object IDs. Never use display-name or email fallback.
        if (actorKey is not { Length: 77 } || !actorKey.StartsWith("jwt:", StringComparison.Ordinal) || actorKey[40] != ':')
            return false;

        return Guid.TryParseExact(actorKey.AsSpan(4, 36), "D", out Guid tenant) && tenant != Guid.Empty
            && Guid.TryParseExact(actorKey.AsSpan(41), "D", out Guid user) && user != Guid.Empty;
    }

    private sealed class SnapshotScopeConverter : JsonConverter<ProjectSnapshotScopeKey>
    {
        public override ProjectSnapshotScopeKey Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var scope = JsonSerializer.Deserialize<SnapshotCoordinates>(ref reader, options)
                ?? throw new JsonException("Missing snapshot coordinates.");
            return ProjectSnapshotScopeKey.Create(ProjectScopeKey.Create(scope.TenantId, scope.WorkspaceId, scope.ProjectId),
                scope.SnapshotId);
        }

        public override void Write(Utf8JsonWriter writer, ProjectSnapshotScopeKey value, JsonSerializerOptions options) =>
            JsonSerializer.Serialize(writer, new SnapshotCoordinates(value.TenantId, value.WorkspaceId, value.ProjectId, value.SnapshotId),
                options);

        private sealed record SnapshotCoordinates(Guid TenantId, Guid WorkspaceId, Guid ProjectId, Guid SnapshotId);
    }
}
