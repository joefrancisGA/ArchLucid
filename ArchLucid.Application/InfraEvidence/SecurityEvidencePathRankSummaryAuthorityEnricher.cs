using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>FND-155 — attach path authority to rank summaries materialized outside rank query (attack-path report export).</summary>
public static class SecurityEvidencePathRankSummaryAuthorityEnricher
{
    public static async Task<IReadOnlyList<SecurityEvidencePathRankSummaryResponse>> EnrichAsync(
        ProjectScopeKey projectScope,
        IReadOnlyDictionary<Guid, SecurityEvidencePathRecord> pathsById,
        IReadOnlyList<SecurityEvidencePathRankSummaryResponse> summaries,
        ISecurityEvidencePathRepository pathRepository,
        IReadOnlyList<SecurityEvidencePathSearchCoverageRecord>? searchCoverageRowsForSnapshot = null,
        CancellationToken cancellationToken = default,
        AttackerSecurityStateBoundedReachabilityIncrementalContext? incrementalContext = null,
        IReadOnlyList<SecurityEvidencePathWithHops>? snapshotSearchPaths = null,
        InventoryPrivilegePathGraphSnapshot? inventoryPrivilegeGraph = null)
    {
        ArgumentNullException.ThrowIfNull(projectScope);
        ArgumentNullException.ThrowIfNull(pathsById);
        ArgumentNullException.ThrowIfNull(summaries);
        ArgumentNullException.ThrowIfNull(pathRepository);

        if (summaries.Count == 0)
        {
            return summaries;
        }

        List<SecurityEvidencePathRankSummaryResponse> enriched = [];

        foreach (SecurityEvidencePathRankSummaryResponse summary in summaries)
        {
            if (!pathsById.TryGetValue(summary.PathId, out SecurityEvidencePathRecord? path))
            {
                enriched.Add(summary);
                continue;
            }

            IReadOnlyList<SecurityEvidencePathHopRecord> hops =
                await pathRepository.ListHopsByPathInScopeAsync(projectScope, summary.PathId, cancellationToken);

            AttackerSecurityStatePathAuthorityResponse? authority =
                AttackerSecurityStatePathAuthorityResolver.TryResolveForPath(
                    path,
                    hops,
                    projectScope,
                    searchCoverageRowsForSnapshot,
                    incrementalContext: incrementalContext,
                    snapshotSearchPaths: snapshotSearchPaths,
                    inventoryPrivilegeGraph: inventoryPrivilegeGraph);

            enriched.Add(CopyWithAuthority(summary, authority));
        }

        return enriched;
    }

    private static SecurityEvidencePathRankSummaryResponse CopyWithAuthority(
        SecurityEvidencePathRankSummaryResponse summary,
        AttackerSecurityStatePathAuthorityResponse? authority) =>
        new()
        {
            PathId = summary.PathId,
            SnapshotId = summary.SnapshotId,
            RankOrder = summary.RankOrder,
            RuleVersion = summary.RuleVersion,
            TechnicalExposureScore = summary.TechnicalExposureScore,
            PrivilegeDepthScore = summary.PrivilegeDepthScore,
            BlastRadiusScore = summary.BlastRadiusScore,
            BusinessConsequenceScore = summary.BusinessConsequenceScore,
            ConfidenceBandScore = summary.ConfidenceBandScore,
            CompositeSortScore = summary.CompositeSortScore,
            ExplanationSummary = summary.ExplanationSummary,
            PathKind = summary.PathKind,
            PathConfidenceBand = summary.PathConfidenceBand,
            ComputedUtc = summary.ComputedUtc,
            AiAgentExposure = summary.AiAgentExposure,
            AiRetrievalStoreWriteExposure = summary.AiRetrievalStoreWriteExposure,
            AiEgressExposure = summary.AiEgressExposure,
            AiDeclaredInfluenceExposure = summary.AiDeclaredInfluenceExposure,
            RelatedCutPoints = summary.RelatedCutPoints,
            StateAwarePathAuthority = authority,
        };
}