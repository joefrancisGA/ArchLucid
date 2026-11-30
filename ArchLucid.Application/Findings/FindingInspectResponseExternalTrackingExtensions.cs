using ArchLucid.Contracts.Findings;

namespace ArchLucid.Application.Findings;

/// <summary>Attaches TB-386 ITSM linkage fields without mutating persistence read-models.</summary>
public static class FindingInspectResponseExternalTrackingExtensions
{
    public static FindingInspectResponse WithExternalTracking(
        this FindingInspectResponse source,
        RunFindingExternalTrackingProjection? tracking)
    {
        ArgumentNullException.ThrowIfNull(source);

        return tracking is null ? source : source.CopyWithExternalTracking(tracking);
    }
}
