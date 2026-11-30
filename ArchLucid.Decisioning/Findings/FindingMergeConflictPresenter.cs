using System.Runtime.CompilerServices;

using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.Findings;

namespace ArchLucid.Decisioning.Findings;

/// <summary>
///     Promotes <see cref="FindingSnapshotConfluentMerger.ConflictEngineType" /> engine failures to
///     first-class finding rows for operator triage and resolution.
/// </summary>
internal static class FindingMergeConflictPresenter
{
    internal const string FindingType = AuthorityAnalysisCoverage.MergeConflictFindingType;
    internal const string PolicyRuleId = "finding-merge-conflict";

    // Keep raw candidates out of normal snapshot serialization. Only the draft writer
    // materializes the payload, and only from markers produced by the trusted merger.
    private static readonly ConditionalWeakTable<Finding, FindingMergeReviewEvidence> DraftEvidence = new();

    internal static void AttachDraftEvidence(FindingsSnapshot snapshot)
    {
        foreach (Finding row in snapshot.Findings)
        {
            row.Properties.Remove(FindingMergeReviewEvidence.PropertyKey);
            if (DraftEvidence.TryGetValue(row, out FindingMergeReviewEvidence? evidence))
                row.Properties[FindingMergeReviewEvidence.PropertyKey] = evidence.ToJson();
        }
    }

    public static IReadOnlyList<Finding> PresentAsFindings(
        IReadOnlyList<FindingSnapshotMergeConflict> conflicts,
        TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(conflicts);
        ArgumentNullException.ThrowIfNull(clock);

        List<Finding> rows = [];

        foreach (FindingSnapshotMergeConflict conflict in conflicts)
        {
            Finding row = MapConflict(conflict.Failure, clock, conflict.ConflictFindingId);
            if (conflict.ReviewEvidence is { } evidence)
                DraftEvidence.Add(row, evidence);
            rows.Add(row);
        }

        return rows;
    }

    public static IReadOnlyList<Finding> PresentAsFindings(
        IReadOnlyList<FindingEngineFailure> conflicts,
        TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(conflicts);
        ArgumentNullException.ThrowIfNull(clock);

        List<Finding> rows = [];

        foreach (FindingEngineFailure conflict in conflicts)
        {
            if (!string.Equals(
                    conflict.EngineType,
                    FindingSnapshotConfluentMerger.ConflictEngineType,
                    StringComparison.Ordinal))
            {
                continue;
            }

            rows.Add(MapConflict(conflict, clock));
        }

        return rows;
    }

    private static Finding MapConflict(
        FindingEngineFailure conflict,
        TimeProvider clock,
        string? findingId = null)
    {
        Dictionary<string, string> properties = new(StringComparer.Ordinal)
        {
            ["findingMerge.conflict"] = bool.TrueString,
            ["findingMerge.exceptionType"] = conflict.ExceptionType ?? string.Empty,
            ["findingMerge.engineType"] = conflict.EngineType ?? string.Empty,
            ["findingMerge.occurredUtc"] = conflict.OccurredUtc.ToString("O"),
        };

        string conflictFindingId = string.IsNullOrWhiteSpace(findingId)
            ? Guid.NewGuid().ToString("N")
            : findingId;

        List<string> evidenceRefs = [];
        FindingEvidenceRefs.TryAppendPolicyRuleId(evidenceRefs, PolicyRuleId);

        return new Finding
        {
            FindingId = conflictFindingId,
            FindingType = FindingType,
            Category = conflict.Category ?? string.Empty,
            PolicyRuleId = PolicyRuleId,
            EngineType = FindingSnapshotConfluentMerger.ConflictEngineType,
            Severity = FindingSeverity.Warning,
            Title = "Finding merge conflict row (not a stored architecture finding)",
            Rationale = string.IsNullOrWhiteSpace(conflict.ErrorMessage)
                ? "Conflicting findings share an ADR 0063 key with different payloads. This row summarizes the merge conflict; it is not a stored finding from an engine."
                : $"{conflict.ErrorMessage.Trim()} This row summarizes the merge conflict; it is not a stored finding from an engine.",
            ConfidenceScore = 1.0,
            HumanReviewStatus = FindingHumanReviewStatus.Pending,
            Properties = properties,
            RelatedNodeIds = [],
            EvidenceRefs = evidenceRefs,
            Trace = new ExplainabilityTrace
            {
                RulesApplied = [PolicyRuleId],
            },
        };
    }
}
