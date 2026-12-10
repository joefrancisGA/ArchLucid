using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>FND-155 — resolve reporting authority for a cited evidence path (shared across read surfaces).</summary>
public static class AttackerSecurityStatePathAuthorityResolver
{
    public static async Task<AttackerSecurityStatePathAuthorityResponse?> TryResolveForPathAsync(
        ISecurityEvidencePathRepository pathRepository,
        ProjectScopeKey projectScope,
        Guid pathId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pathRepository);
        ArgumentNullException.ThrowIfNull(projectScope);

        if (pathId == Guid.Empty)
        {
            return null;
        }

        SecurityEvidencePathRecord? path =
            await pathRepository.TryGetByIdInScopeAsync(projectScope, pathId, cancellationToken);

        if (path is null)
        {
            return null;
        }

        IReadOnlyList<SecurityEvidencePathHopRecord> hops =
            await pathRepository.ListHopsByPathInScopeAsync(projectScope, pathId, cancellationToken);

        return TryResolveForPath(path, hops, projectScope);
    }

    public static AttackerSecurityStatePathAuthorityResponse? TryResolveForPath(
        SecurityEvidencePathRecord path,
        IReadOnlyList<SecurityEvidencePathHopRecord> hops,
        ProjectScopeKey projectScope)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(hops);
        ArgumentNullException.ThrowIfNull(projectScope);

        if (hops.Count == 0)
        {
            return null;
        }

        return AttackerSecurityStatePathAuthorityGateEvaluator.Evaluate(path, hops, projectScope);
    }
}