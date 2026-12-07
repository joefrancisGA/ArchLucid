using System.Text.Json;

using ArchLucid.Application.OperationalDependencies;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ArchLucid.Api.Security;

internal sealed record OperationalContinuityAttestation(string Purpose, int SchemaVersion, DateTimeOffset IssuedAt,
    OperationalContinuityScenarioPackage Package, OperationalSafetyPlanningFacts? PlanningFacts = null);

/// <summary>Reads a preprovisioned continuity scenario. Disabled unless the exact scope is enabled.</summary>
internal sealed class SignedOperationalContinuitySource(
    IConfiguration configuration,
    TimeProvider clock,
    ILogger<SignedOperationalContinuitySource> logger)
    : IOperationalContinuityEvidenceSource
{
    internal const string Section = "SecureNow:OperationalContinuityEvidence";
    internal const string Purpose = "archlucid.operational-continuity-scenario";

    public async Task<OperationalContinuityScenarioPackage?> ReadAsync(OperationalContinuityContext context, CancellationToken ct)
    {
        var scope = context.Scope;
        var verified = await SignedOperationalScopeSpool.ReadAsync(configuration, Section, ".continuity.json",
            scope.TenantId, scope.WorkspaceId, scope.ProjectId, context.Source.SnapshotId, ct);
        if (verified is null)
            return null;

        try
        {
            var proof = JsonSerializer.Deserialize<OperationalContinuityAttestation>(verified.Payload);
            var now = clock.GetUtcNow();
            if (proof is not { Purpose: Purpose, SchemaVersion: 1, Package: { Receipt: { } receipt } package }
                || receipt.Context != context || receipt.ObservedAt > proof.IssuedAt || proof.IssuedAt > now
                || receipt.ExpiresAt <= now || receipt.ExpiresAt - receipt.ObservedAt > OperationalRouteEvidenceReader.MaximumObservationAge
                || receipt.Nodes is not { Count: > 0 and <= 48 } || receipt.Groups is not { Count: > 0 and <= 96 }
                || package.Changes is not { Count: > 0 and <= 4 }
                || receipt.Nodes.Any(n => n is null || string.IsNullOrWhiteSpace(n.EvidenceId))
                || receipt.Groups.Any(g => g is null || string.IsNullOrWhiteSpace(g.EvidenceId))
                || receipt.Objective is { } objective && string.IsNullOrWhiteSpace(objective.EvidenceId))
                return null;

            // Reject contradictory duplicates only; a single present copy is enough for fail-closed validation.
            bool hasContradictoryPlanningFacts = proof.PlanningFacts is not null
                && package.PlanningFacts is not null
                && proof.PlanningFacts != package.PlanningFacts;
            bool hasInvalidPlanningFacts =
                !OperationalSafetyPolicyRules.IsValidPlanningFacts(proof.PlanningFacts ?? package.PlanningFacts);

            if (hasContradictoryPlanningFacts || hasInvalidPlanningFacts)
            {
                string branch = hasContradictoryPlanningFacts ? "contradictory" : "invalid";
                logger.LogWarning(
                    "Rejected signed operational continuity package for tenant {TenantId} workspace {WorkspaceId} project {ProjectId} snapshot {SnapshotId}: planning-facts-{Branch}.",
                    scope.TenantId,
                    scope.WorkspaceId,
                    scope.ProjectId,
                    context.Source.SnapshotId,
                    branch);
                return null;
            }

            ct.ThrowIfCancellationRequested();
            string id = "signed-continuity:sha256:" + verified.Digest;
            var planningFacts = proof.PlanningFacts ?? package.PlanningFacts;
            return package with
            {
                PlanningFacts = planningFacts,
                Receipt = receipt with
                {
                    Nodes = receipt.Nodes.Select((n, i) => n with { EvidenceId = $"{id}/node/{i}" }).ToArray(),
                    Groups = receipt.Groups.Select((g, i) => g with { EvidenceId = $"{id}/group/{i}" }).ToArray(),
                    Objective = receipt.Objective is { } slo ? slo with { EvidenceId = $"{id}/objective" } : null,
                },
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
