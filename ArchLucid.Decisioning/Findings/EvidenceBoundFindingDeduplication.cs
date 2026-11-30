using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Decisioning.Findings;

/// <summary>A read-only first slice of FND-066. It never merges, transfers disposition, or modifies a finding.</summary>
public static class EvidenceBoundFindingDeduplication
{
    private const int MaxReferences = 16;
    private const int MaxReferenceLength = 512;

    /// <summary>Source bindings resolved by the authorized evidence reader, not supplied by a model.</summary>
    public sealed record Source(ProjectScopeKey Project, string AssetKey, Guid SnapshotId, Finding Finding,
        IReadOnlyList<string> ResolvedEvidenceRefs);

    /// <summary>An untrusted suggestion, bound to exact snapshots, finding IDs and per-source citations.</summary>
    public sealed record Proposal(Guid LeftSnapshotId, string LeftFindingId, IReadOnlyList<string> LeftCitations,
        Guid RightSnapshotId, string RightFindingId, IReadOnlyList<string> RightCitations);

    public enum Disposition
    {
        NotComparable,
        NoMatch,
        ExactDuplicate,
        HumanReviewRequired,
    }

    /// <summary>Classifies only evidence the caller has already authorized and resolved for the exact project.</summary>
    public static Disposition Assess(ProjectScopeKey authorizedProject, Source left, Source right, Proposal? proposal = null)
    {
        ArgumentNullException.ThrowIfNull(authorizedProject);
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        if (!IsBound(authorizedProject, left) || !IsBound(authorizedProject, right) ||
            !string.Equals(left.AssetKey, right.AssetKey, StringComparison.Ordinal) ||
            (left.SnapshotId == right.SnapshotId &&
             string.Equals(left.Finding.FindingId, right.Finding.FindingId, StringComparison.Ordinal)))
            return Disposition.NotComparable;

        string? leftKey = FindingSnapshotMergeKey.TryBuildCanonicalKey(left.Finding, authorizedProject, left.AssetKey);
        string? rightKey = FindingSnapshotMergeKey.TryBuildCanonicalKey(right.Finding, authorizedProject, right.AssetKey);
        if (leftKey is null || rightKey is null)
            return Disposition.NotComparable;

        if (string.Equals(leftKey, rightKey, StringComparison.Ordinal))
        {
            bool equivalent = FindingPayloadOrdinalEqualityComparer.Instance.Equals(left.Finding, right.Finding)
                && left.Finding.Payload is null && right.Finding.Payload is null
                && left.Finding.PayloadType is null && right.Finding.PayloadType is null
                && left.Finding.Properties.Count == 0 && right.Finding.Properties.Count == 0
                && left.Finding.RelatedNodeIds.SequenceEqual(right.Finding.RelatedNodeIds, StringComparer.Ordinal)
                && new HashSet<string>(left.ResolvedEvidenceRefs, StringComparer.Ordinal).SetEquals(right.ResolvedEvidenceRefs);
            return equivalent ? Disposition.ExactDuplicate : Disposition.HumanReviewRequired;
        }

        return proposal is not null &&
            Binds(proposal.LeftSnapshotId, proposal.LeftFindingId, proposal.LeftCitations, left) &&
            Binds(proposal.RightSnapshotId, proposal.RightFindingId, proposal.RightCitations, right)
            ? Disposition.HumanReviewRequired
            : Disposition.NoMatch;
    }

    private static bool IsBound(ProjectScopeKey project, Source source) =>
        project == source.Project && source.SnapshotId != Guid.Empty &&
        !string.IsNullOrWhiteSpace(source.Finding.FindingId) &&
        !string.IsNullOrWhiteSpace(source.AssetKey) &&
        HasBoundedRefs(source.ResolvedEvidenceRefs) && HasBoundedRefs(source.Finding.EvidenceRefs) &&
        new HashSet<string>(source.ResolvedEvidenceRefs, StringComparer.Ordinal).SetEquals(source.Finding.EvidenceRefs);

    private static bool Binds(Guid snapshotId, string findingId, IReadOnlyList<string> citations, Source source) =>
        snapshotId == source.SnapshotId && string.Equals(findingId, source.Finding.FindingId, StringComparison.Ordinal)
        && HasBoundedRefs(citations)
        && citations.All(reference => source.ResolvedEvidenceRefs.Contains(reference, StringComparer.Ordinal));

    private static bool HasBoundedRefs(IReadOnlyList<string>? refs) =>
        refs is { Count: > 0 and <= MaxReferences } &&
        refs.All(reference => reference is { Length: > 0 and <= MaxReferenceLength } && !string.IsNullOrWhiteSpace(reference));
}
