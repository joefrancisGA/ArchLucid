using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>Maps ranked path ids to open findings tagged as retrieval store write exposure (FND-188).</summary>
public static class OperationalSecurityPathAiRetrievalStoreWriteExposureResolver
{
    public static async Task<HashSet<Guid>> ResolvePathIdsAsync(
        ProjectScopeKey scope,
        IReadOnlyList<(Guid PathId, Guid SnapshotId)> rankedPaths,
        IProjectScopedOperationalSecurityFindingRepository findingRepository,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(rankedPaths);
        ArgumentNullException.ThrowIfNull(findingRepository);

        HashSet<Guid> exposedPathIds = [];

        if (rankedPaths.Count == 0)
        {
            return exposedPathIds;
        }

        HashSet<Guid> pagePathIds = rankedPaths
            .Select(pair => pair.PathId)
            .Where(id => id != Guid.Empty)
            .ToHashSet();

        if (pagePathIds.Count == 0)
        {
            return exposedPathIds;
        }

        Dictionary<Guid, List<Guid>> findingIdsByPath = [];

        foreach (Guid snapshotId in rankedPaths.Select(pair => pair.SnapshotId).Where(id => id != Guid.Empty).Distinct())
        {
            IReadOnlyDictionary<Guid, IReadOnlyList<Guid>> findingsForSnapshot =
                await findingRepository.ListFindingIdsBySnapshotInScopeAsync(scope, snapshotId, cancellationToken);

            foreach (KeyValuePair<Guid, IReadOnlyList<Guid>> pair in findingsForSnapshot)
            {
                if (!pagePathIds.Contains(pair.Key))
                {
                    continue;
                }

                if (!findingIdsByPath.TryGetValue(pair.Key, out List<Guid>? findingIds))
                {
                    findingIds = [];
                    findingIdsByPath[pair.Key] = findingIds;
                }

                findingIds.AddRange(pair.Value);
            }
        }

        Guid[] allFindingIds = findingIdsByPath.Values
            .SelectMany(ids => ids)
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToArray();

        if (allFindingIds.Length == 0)
        {
            return exposedPathIds;
        }

        IReadOnlyList<OperationalSecurityFindingRecord> findings =
            await findingRepository.ListByIdsInScopeAsync(scope, allFindingIds, cancellationToken);

        Dictionary<Guid, OperationalSecurityFindingRecord> openFindingById = findings
            .Where(finding => finding.Status is OperationalSecurityFindingStatus.Open
                or OperationalSecurityFindingStatus.Recurred)
            .ToDictionary(finding => finding.FindingId);

        if (openFindingById.Count == 0)
        {
            return exposedPathIds;
        }

        IReadOnlyList<OperationalSecurityFindingMetadataRecord> metadataRows =
            await findingRepository.ListMetadataByFindingIdsInScopeAsync(
                scope,
                openFindingById.Keys.ToArray(),
                cancellationToken);

        ILookup<Guid, OperationalSecurityFindingMetadataRecord> metadataByFindingId =
            metadataRows.ToLookup(row => row.FindingId);

        foreach (KeyValuePair<Guid, List<Guid>> pair in findingIdsByPath)
        {
            foreach (Guid findingId in pair.Value)
            {
                if (!openFindingById.TryGetValue(findingId, out OperationalSecurityFindingRecord? finding))
                {
                    continue;
                }

                IReadOnlyList<OperationalSecurityFindingMetadataRecord> findingMetadata =
                    metadataByFindingId[findingId].ToArray();

                if (!OperationalFindingAiRetrievalStoreWriteExposureDetector.IsTagged(finding, findingMetadata))
                {
                    continue;
                }

                exposedPathIds.Add(pair.Key);

                break;
            }
        }

        return exposedPathIds;
    }
}