using ArchLucid.Core.Scoping;

using static ArchLucid.Application.InfraEvidence.Temporal.TemporalRecollectionRunner;

namespace ArchLucid.Application.InfraEvidence.Temporal;

/// <summary>Authorized, read-only seam for one scoped requirement refresh. Production may decline per resource.</summary>
internal interface ITemporalObservationRefreshReader
{
    Task<Refresh> ReadAsync(
        ProjectSnapshotScopeKey scope,
        TemporalEvidence.Requirement subject,
        CancellationToken cancellationToken = default);
}