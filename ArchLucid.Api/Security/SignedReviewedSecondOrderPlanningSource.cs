using System.Text.Json;

using ArchLucid.Application.InfraEvidence.OperationalImpact;
using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Core.Scoping;
using ArchLucid.Host.Core.Auth.Services;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace ArchLucid.Api.Security;

internal sealed class SignedReviewedSecondOrderPlanningSource(IConfiguration configuration, IHttpContextAccessor http,
    TimeProvider clock) : IReviewedSecondOrderPlanningSource
{
    internal const string Section = "InfraEvidence:ReviewedSecondOrderPlanning";
    internal const string Purpose = "archlucid.infra-evidence.reviewed-second-order-planning";
    internal const string Suffix = ".reviewed-second-order.json";

    internal sealed record Attestation(string Purpose, int SchemaVersion, DateTimeOffset IssuedAt,
        IReadOnlyList<string> ActorKeys, WireInput Input);

    internal sealed record WireInput(DateTimeOffset ExpiresAt, WireReview Review);

    internal sealed record WireReview(
        Guid TenantId,
        Guid WorkspaceId,
        Guid ProjectId,
        Guid SnapshotId,
        WireScenario Baseline,
        WireScenario Proposed,
        WirePolicy Policy,
        IReadOnlyList<WireContingency> Contingencies);

    internal sealed record WireScenario(IReadOnlyList<WireNode> Nodes, IReadOnlyList<string> Removed, bool TopologyComplete);

    internal sealed record WireNode(string Id, string State, bool Critical, IReadOnlyList<IReadOnlyList<string>> Requires);

    internal sealed record WirePolicy(IReadOnlyList<string> Protected, int MaxCriticalOutages, bool? Preflight, bool? Rollback, bool? Approval);

    internal sealed record WireContingency(IReadOnlyList<string> DependencyIds);

    public async Task<ReviewedSecondOrderPlanningInput?> ReadAsync(ProjectScopeKey scope, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var principal = http.HttpContext?.User;
        string? actorKey = HttpActorContext.TryGetJwtActorId(principal);
        if (actorKey is null || !SignedReviewedOperationalPlanSource.TryBindDelegatedActor(principal, actorKey))
        {
            return null;
        }

        var verified = await SignedOperationalScopeSpool.ReadAsync(configuration, Section, Suffix,
            scope.TenantId, scope.WorkspaceId, scope.ProjectId, scope.ProjectId, cancellationToken);
        if (verified is null)
        {
            return null;
        }

        try
        {
            var proof = JsonSerializer.Deserialize<Attestation>(verified.Payload, SignedReviewedOperationalPlanSource.Wire);
            var now = clock.GetUtcNow();
            if (proof is not { Purpose: Purpose, SchemaVersion: 1, ActorKeys: { Count: > 0 and <= 64 },
                    Input: { Review: { } wire } input }
                || proof.IssuedAt.Offset != TimeSpan.Zero || input.ExpiresAt.Offset != TimeSpan.Zero
                || proof.IssuedAt > now || input.ExpiresAt <= now || input.ExpiresAt - proof.IssuedAt > TimeSpan.FromMinutes(30)
                || !proof.ActorKeys.Contains(actorKey, StringComparer.OrdinalIgnoreCase)
                || wire.TenantId != scope.TenantId || wire.WorkspaceId != scope.WorkspaceId || wire.ProjectId != scope.ProjectId)
            {
                return null;
            }

            ProjectSnapshotScopeKey snapshot = ProjectSnapshotScopeKey.Create(scope, wire.SnapshotId);
            RemediationPortfolioSecondOrderReview review = new(
                snapshot,
                ToScenario(wire.Baseline),
                ToScenario(wire.Proposed),
                ToPolicy(wire.Policy),
                wire.Contingencies.Select(row => new OperationalDependencyContingency(row.DependencyIds)).ToArray());

            return new ReviewedSecondOrderPlanningInput(input.ExpiresAt, review);
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }

    private static OperationalScenario ToScenario(WireScenario wire)
    {
        OperationalDependencyNode[] nodes = wire.Nodes.Select(node =>
        {
            OperationalAvailability state = node.State switch
            {
                "available" => OperationalAvailability.Available,
                "unavailable" => OperationalAvailability.Unavailable,
                "unknown" => OperationalAvailability.Unknown,
                _ => throw new ArgumentException("Invalid node state."),
            };

            return new OperationalDependencyNode(node.Id, state, node.Critical, node.Requires);
        }).ToArray();

        return new OperationalScenario(nodes, wire.Removed, wire.TopologyComplete);
    }

    private static OperationalSafetyPolicy ToPolicy(WirePolicy wire) =>
        new(wire.Protected, wire.MaxCriticalOutages, wire.Preflight, wire.Rollback, wire.Approval);
}