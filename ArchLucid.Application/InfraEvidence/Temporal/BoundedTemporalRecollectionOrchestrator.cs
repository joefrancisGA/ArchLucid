using ArchLucid.Core.InfraEvidence.Temporal;
using ArchLucid.Core.Scoping;

using static ArchLucid.Application.InfraEvidence.Temporal.TemporalEvidence;
using static ArchLucid.Application.InfraEvidence.Temporal.TemporalRecollectionRunner;

namespace ArchLucid.Application.InfraEvidence.Temporal;

/// <summary>Coordinates planner and runner without mutating retained observations or sealed snapshot rows.</summary>
internal static class BoundedTemporalRecollectionOrchestrator
{
    internal sealed record Request(
        ProjectSnapshotScopeKey Scope,
        IReadOnlyList<Requirement> Required,
        IReadOnlyList<Observation> Retained,
        int AttemptLimit,
        DateTimeOffset DeadlineUtc);

    internal static async Task<Result?> TryRecollectAsync(
        Request request,
        ITemporalObservationRefreshReader refreshReader,
        TimeProvider clock,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(refreshReader);
        ArgumentNullException.ThrowIfNull(clock);

        if (request.Required.Count == 0)
            return null;

        return await RecollectAsync(
            request.Scope,
            request.Required,
            request.Retained,
            request.AttemptLimit,
            request.DeadlineUtc,
            clock,
            async (scope, subject, token) =>
            {
                Refresh response = await refreshReader.ReadAsync(scope, subject, token);

                return response;
            },
            cancellationToken);
    }

    internal static Requirement[] OrderRequiredForImpact(
        IReadOnlyList<TemporalRequirement> coreRequired,
        IReadOnlyDictionary<Guid, int>? hopOrdinalByResourceId = null)
    {
        TemporalRequirement[] ordered =
            TemporalRecollectionImpactOrdering.OrderForImpact(coreRequired, hopOrdinalByResourceId).ToArray();

        return ordered.Select(r => new Requirement(r.ResourceId, r.AssertionKey)).ToArray();
    }
}