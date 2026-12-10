using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>FND-151/153 — canonical trace build from stored path hops plus snapshot coverage gaps.</summary>
public static class AttackerSecurityStateTraceAssembly
{
    public static AttackerSecurityStateTraceResponse Build(
        SecurityEvidencePathRecord path,
        IReadOnlyList<SecurityEvidencePathHopRecord> hops,
        ProjectScopeKey scope,
        IReadOnlyList<SecurityEvidencePathSearchCoverageRecord>? searchCoverageRows = null,
        IReadOnlyList<SecurityEvidencePathWithHops>? snapshotSearchPaths = null,
        InventoryPrivilegePathGraphSnapshot? inventoryPrivilegeGraph = null)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(hops);
        ArgumentNullException.ThrowIfNull(scope);

        AttackerSecurityStateTraceResponse trace =
            AttackerSecurityStateTraceProjector.Project(path, hops, scope);

        if (snapshotSearchPaths is not null)
        {
            AttackerSecurityStateTraceAlternateTransitionDiscoverer.ApplyFromSnapshotSearchGraph(
                trace,
                path.PathId,
                scope,
                snapshotSearchPaths);
        }

        if (inventoryPrivilegeGraph is not null)
        {
            AttackerSecurityStateTraceInventoryGraphAlternateDiscoverer.Apply(
                trace,
                path,
                hops,
                scope,
                inventoryPrivilegeGraph);
        }

        if (searchCoverageRows is not null)
        {
            AttackerSecurityStateTraceCoverageGapEnricher.ApplySearchCoverageRows(trace, searchCoverageRows);
        }

        return trace;
    }
}