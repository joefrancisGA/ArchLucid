using ArchLucid.Core.Scoping;

using static ArchLucid.Application.InfraEvidence.Temporal.TemporalRecollectionRunner;

namespace ArchLucid.Application.InfraEvidence.Temporal;

/// <summary>Default production seam: targeted per-assertion refresh is not bound to Azure inventory collection.</summary>
internal sealed class DecliningTemporalObservationRefreshReader : ITemporalObservationRefreshReader
{
    public static DecliningTemporalObservationRefreshReader Instance { get; } = new();

    private DecliningTemporalObservationRefreshReader()
    {
    }

    public Task<Refresh> ReadAsync(
        ProjectSnapshotScopeKey scope,
        TemporalEvidence.Requirement subject,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(new Refresh(ReadStatus.Unavailable, null, null, null, null, null));
    }
}