using ArchLucid.Contracts.Architecture;

namespace ArchLucid.Application.Architecture;

public static class SystemicRootCauseBenefitDedupCalculator
{
    private const long FindingWeight = 1;
    private const long PathWeight = 2;
    private const long CutPointWeight = 3;

    public static SystemicBenefitDedupSummary Compute(IReadOnlyList<SystemicRootCauseCandidate> candidates)
    {
        ArgumentNullException.ThrowIfNull(candidates);

        HashSet<string> dedupedFindings = new(StringComparer.Ordinal);
        HashSet<string> dedupedPaths = new(StringComparer.Ordinal);
        HashSet<string> dedupedCutPoints = new(StringComparer.Ordinal);
        long rawFindingCount = 0;
        long rawPathCount = 0;
        long rawCutPointCount = 0;

        foreach (SystemicRootCauseCandidate candidate in candidates)
        {
            foreach (string findingId in candidate.CorrelatedFindingIds)
            {
                rawFindingCount++;

                if (!string.IsNullOrWhiteSpace(findingId))
                {
                    dedupedFindings.Add(findingId);
                }
            }

            foreach (string pathId in candidate.CorrelatedAttackPathIds)
            {
                rawPathCount++;

                if (!string.IsNullOrWhiteSpace(pathId))
                {
                    dedupedPaths.Add(pathId);
                }
            }

            foreach (string cutPointId in candidate.CorrelatedCutPointIds)
            {
                rawCutPointCount++;

                if (!string.IsNullOrWhiteSpace(cutPointId))
                {
                    dedupedCutPoints.Add(cutPointId);
                }
            }
        }

        long dedupedPoints = (dedupedFindings.Count * FindingWeight)
            + (dedupedPaths.Count * PathWeight)
            + (dedupedCutPoints.Count * CutPointWeight);
        long resourceLayerDoubleCount = rawFindingCount * FindingWeight
            + rawPathCount * PathWeight
            + rawCutPointCount * CutPointWeight;

        return new SystemicBenefitDedupSummary
        {
            RawCorrelatedFindingCount = (int)rawFindingCount,
            DedupedFindingCount = dedupedFindings.Count,
            RawCorrelatedPathCount = (int)rawPathCount,
            DedupedPathCount = dedupedPaths.Count,
            RawCorrelatedCutPointCount = (int)rawCutPointCount,
            DedupedCutPointCount = dedupedCutPoints.Count,
            DedupedModeledCoveragePoints = dedupedPoints,
            ResourceLayerDoubleCountedPoints = resourceLayerDoubleCount,
        };
    }

    public static long ScoreFindings(IReadOnlyCollection<string> findingIds) =>
        findingIds.Count * FindingWeight;
}