using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>FND-155 — resolve reporting authority for a cited evidence path (shared across read surfaces).</summary>
public static class AttackerSecurityStatePathAuthorityResolver
{
    public static async Task<AttackerSecurityStatePathAuthorityResponse?> TryResolveForPathAsync(
        ISecurityEvidencePathRepository pathRepository,
        ISecurityEvidencePathSearchCoverageRepository searchCoverageRepository,
        ScopeContext scope,
        Guid pathId,
        CancellationToken cancellationToken = default,
        AttackerSecurityStateBoundedReachabilityIncrementalContext? incrementalContext = null)
    {
        ArgumentNullException.ThrowIfNull(pathRepository);
        ArgumentNullException.ThrowIfNull(searchCoverageRepository);
        ArgumentNullException.ThrowIfNull(scope);

        ProjectScopeKey projectScope = scope.ToProjectScopeKey();

        if (pathId == Guid.Empty)
        {
            return null;
        }

        SecurityEvidencePathRecord? path =
            await pathRepository.TryGetByIdInScopeAsync(projectScope, pathId, cancellationToken)
                .ConfigureAwait(false);

        if (path is null)
        {
            return null;
        }

        IReadOnlyList<SecurityEvidencePathHopRecord> hops =
            await pathRepository.ListHopsByPathInScopeAsync(projectScope, pathId, cancellationToken)
                .ConfigureAwait(false);

        IReadOnlyList<SecurityEvidencePathSearchCoverageRecord> searchCoverage =
            await searchCoverageRepository.ListBySnapshotAsync(scope, path.SnapshotId, cancellationToken)
                .ConfigureAwait(false);

        IReadOnlyList<SecurityEvidencePathWithHops>? snapshotSearchPaths = null;

        if (path.SnapshotId != Guid.Empty)
        {
            ProjectSnapshotScopeKey snapshotScope =
                ProjectSnapshotScopeKey.Create(projectScope, path.SnapshotId);

            snapshotSearchPaths =
                await pathRepository.ListWithHopsBySnapshotAsync(snapshotScope, cancellationToken)
                    .ConfigureAwait(false);
        }

        return TryResolveForPath(
            path,
            hops,
            projectScope,
            searchCoverage,
            incrementalContext: incrementalContext,
            snapshotSearchPaths: snapshotSearchPaths);
    }

    public static AttackerSecurityStatePathAuthorityResponse? TryResolveForPath(
        SecurityEvidencePathRecord path,
        IReadOnlyList<SecurityEvidencePathHopRecord> hops,
        ProjectScopeKey projectScope,
        IReadOnlyList<SecurityEvidencePathSearchCoverageRecord>? searchCoverageRows = null,
        AttackerSecurityStateBoundedReachabilityIncrementalContext? incrementalContext = null,
        IReadOnlyList<SecurityEvidencePathWithHops>? snapshotSearchPaths = null)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(hops);
        ArgumentNullException.ThrowIfNull(projectScope);

        if (hops.Count == 0)
        {
            return null;
        }

        return AttackerSecurityStatePathAuthorityGateEvaluator.Evaluate(
            path,
            hops,
            projectScope,
            searchCoverageRows: searchCoverageRows,
            incrementalContext: incrementalContext,
            snapshotSearchPaths: snapshotSearchPaths);
    }
}