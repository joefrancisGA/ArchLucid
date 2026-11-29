using ArchLucid.Contracts.Findings;

namespace ArchLucid.Decisioning.Findings;

/// <summary>
///     Confluent in-snapshot join keyed by ADR 0063 identity.
///     Payload-equal partitions keep the lowest <c>EngineType</c> (ordinal);
///     payload-unequal partitions keep that primary and emit a conflict failure.
/// </summary>
internal static class FindingSnapshotConfluentMerger
{
    internal const string ConflictEngineType = FindingMergeReviewEvidence.ConflictEngine;

    internal const string ConflictExceptionType = FindingMergeReviewEvidence.ConflictType;

    public static FindingSnapshotMergeResult Merge(IReadOnlyList<Finding> findings, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(findings);
        ArgumentNullException.ThrowIfNull(clock);

        if (findings.Count == 0)
            return new FindingSnapshotMergeResult([], []);

        List<Finding> kept = [];
        List<FindingSnapshotMergeConflict> conflicts = [];

        IEnumerable<IGrouping<string, Finding>> partitions = findings.GroupBy(
            FindingSnapshotMergeKey.FromFinding,
            StringComparer.Ordinal);

        foreach (IGrouping<string, Finding> partition in partitions)
        {
            List<Finding> members = [.. partition.Where(static f => f is not null)];

            if (members.Count == 0)
                continue;

            Finding primary = SelectPrimary(members);
            if (members.Count == 1 || AreAllPayloadEqual(members))
            {
                PreserveMuteFromPartition(primary, members);
                kept.Add(primary);
                continue;
            }

            kept.Add(primary);

            string conflictFindingId = Guid.NewGuid().ToString("N");
            List<WithheldFindingSummary> dropped = [];

            foreach (Finding member in members)
            {
                if (ReferenceEquals(member, primary))
                {
                    continue;
                }

                dropped.Add(WithheldFindingSummaryMapper.FromMergeDroppedFinding(member, conflictFindingId));
            }

            conflicts.Add(
                new FindingSnapshotMergeConflict(
                    CreateConflictFailure(members, clock),
                    conflictFindingId,
                    dropped,
                    FindingMergeReviewEvidence.Capture(primary, members)));
        }

        return new FindingSnapshotMergeResult(kept, conflicts);
    }

    private static Finding SelectPrimary(IReadOnlyList<Finding> members)
    {
        return members
            .OrderBy(static f => f.EngineType ?? string.Empty, StringComparer.Ordinal)
            .ThenBy(static f => f.FindingId ?? string.Empty, StringComparer.Ordinal)
            .First();
    }

    private static void PreserveMuteFromPartition(Finding primary, IReadOnlyList<Finding> members)
    {
        Finding? mutedMember = members.FirstOrDefault(static member => member.IsMuted);

        if (mutedMember is null)
            return;

        primary.IsMuted = true;

        if (string.IsNullOrWhiteSpace(primary.MuteReason))
            primary.MuteReason = mutedMember.MuteReason;
    }

    private static bool AreAllPayloadEqual(IReadOnlyList<Finding> members)
    {
        Finding first = members[0];

        return members.All(f => FindingPayloadOrdinalEqualityComparer.Instance.Equals(f, first));
    }

    private static FindingEngineFailure CreateConflictFailure(IReadOnlyList<Finding> members, TimeProvider clock)
    {
        Finding primary = SelectPrimary(members);

        return new FindingEngineFailure
        {
            EngineType = ConflictEngineType,
            Category = primary.Category ?? string.Empty,
            ErrorMessage = FindingMergeReviewEvidence.DescribeFailure(
                members.Select(member => member.EngineType ?? string.Empty),
                members.Select(member => member.FindingId ?? string.Empty)),
            ExceptionType = ConflictExceptionType,
            DurationMs = 0,
            OccurredUtc = clock.UtcNowDateTime(),
        };
    }
}
