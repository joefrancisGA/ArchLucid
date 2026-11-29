using ArchLucid.Contracts.Findings;
using ArchLucid.Decisioning.Findings;

namespace ArchLucid.Decisioning.Services;

/// <summary>
///     Merges additional findings into an authority snapshot using ADR 0063 confluent join.
/// </summary>
public static class FindingsSnapshotAuthorityMerger
{
    /// <summary>Materializes original candidates only for a scope-bound, private pre-seal draft.</summary>
    public static void PreparePreSealReviewDraft(FindingsSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        FindingMergeConflictPresenter.AttachDraftEvidence(snapshot);
    }

    public static void MergeAdditionalFindings(
        FindingsSnapshot snapshot,
        IReadOnlyList<Finding> additionalFindings,
        TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(additionalFindings);
        ArgumentNullException.ThrowIfNull(clock);

        if (additionalFindings.Count == 0)
            return;

        List<Finding> gatedFindings = AuthorityFindingAuthorityGate.ForAuthoritySnapshotMerge(additionalFindings);

        if (gatedFindings.Count == 0)
            return;

        // The synthetic operator queue is not a source engine stream and must never be merged into itself.
        List<Finding> managed = snapshot.Findings.Where(IsManagedConflictMarker).ToList();
        List<Finding> combined = [.. snapshot.Findings.Where(finding => !IsManagedConflictMarker(finding)), .. gatedFindings];
        FindingSnapshotMergeResult mergeResult = FindingSnapshotConfluentMerger.Merge(combined, clock);

        snapshot.Findings = [.. mergeResult.Findings, .. managed];
        snapshot.EngineFailures.AddRange(mergeResult.Conflicts.Select(static conflict => conflict.Failure));
        snapshot.WithheldFindings.AddRange(mergeResult.Conflicts.SelectMany(static conflict => conflict.Dropped));
        snapshot.Findings.AddRange(FindingMergeConflictPresenter.PresentAsFindings(mergeResult.Conflicts, clock));
        FindingsSnapshotWithheldAdvisoryEngineFailuresApplicator.Apply(snapshot);
    }
    private static bool IsManagedConflictMarker(Finding finding) =>
        finding.EngineType == FindingMergeReviewEvidence.ConflictEngine &&
        finding.FindingType is FindingMergeReviewEvidence.ConflictType or FindingMergeReviewEvidence.ResolvedType;
}
