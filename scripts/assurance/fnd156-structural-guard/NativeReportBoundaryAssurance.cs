using ArchLucid.Application.InfraEvidence;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

internal static class NativeReportBoundaryAssurance
{
    private static readonly Guid Snapshot = new("bbbbbbbb-0000-0000-0000-000000000001");
    private static readonly Guid OtherSnapshot = new("bbbbbbbb-0000-0000-0000-000000000002");
    private static readonly Guid PathId = new("cccccccc-0000-0000-0000-000000000001");

    internal static IReadOnlyList<Observation> Run()
    {
        List<Observation> observed = [];

        // These are synthetic rows at the existing report boundary, not translated
        // traversal budgets or a claim that the product evaluated symbolic witnesses.
        foreach (var (kind, reason, limit) in new[]
        {
            (SecurityEvidencePathSearchLimitKind.MaxPaths, "search-stopped-max-paths", 2),
            (SecurityEvidencePathSearchLimitKind.MaxDepth, "search-stopped-max-depth", 1),
            (SecurityEvidencePathSearchLimitKind.MaxFanOut, "search-stopped-max-fan-out", 3),
            (SecurityEvidencePathSearchLimitKind.IncompleteIdentityEvidence, "incomplete-identity-evidence", 0),
        })
        {
            var report = Assemble(coverage: [Gap(kind, limit, 0)]);
            var group = Observe(reason, report, 0, [reason], observed).Single();
            if (group.LimitValue != limit || group.PathsEmitted != 0 || group.PathIds.Count != 0
                || group.PathCount.HasValue || string.IsNullOrWhiteSpace(group.WhyText))
            {
                throw new InvalidOperationException($"Incorrect coverage details for {reason}.");
            }
        }

        var mixed = Assemble([ConfirmedPath()], [Rank(Snapshot)],
            [Gap(SecurityEvidencePathSearchLimitKind.MaxDepth, 2, 1)]);
        var mixedGap = Observe("ranked-path-does-not-hide-depth-limit", mixed, 1,
            ["search-stopped-max-depth"], observed).Single();
        if (mixed.VulnerableAttackPaths.Single().PathId != PathId || mixedGap.PathsEmitted != 1
            || mixedGap.PathIds.Count != 0 || mixedGap.LimitValue != 2)
        {
            throw new InvalidOperationException("Ranked path and unresolved search limit must remain distinct.");
        }

        var wrongSnapshotRank = Assemble([ConfirmedPath()], [Rank(OtherSnapshot)]);
        var unranked = Observe("other-snapshot-rank-does-not-cover-path", wrongSnapshotRank, 0,
            ["vulnerable-paths-unranked"], observed).Single();
        if (!unranked.PathIds.SequenceEqual([PathId]) || unranked.PathCount != 1)
            throw new InvalidOperationException("An unmatched rank did not preserve the unranked path.");

        var insufficient = Assemble([new()
        {
            PathId = PathId,
            SnapshotId = Snapshot,
            PathKind = PathKind.Privilege,
            PathConfidenceBand = PathConfidenceBand.InsufficientEvidence,
        }], [Rank(Snapshot)]);
        var unresolved = Observe("rank-does-not-promote-insufficient-evidence", insufficient, 0,
            ["insufficient-evidence-unspecified"], observed).Single();
        if (!unresolved.PathIds.SequenceEqual([PathId]) || unresolved.PathCount != 1)
            throw new InvalidOperationException("Insufficient evidence did not retain the correct path.");

        Observe("empty-projection-not-completion-evidence", Assemble(), 0, [], observed);
        return observed;
    }

    private static SecurityEvidencePathReportResponse Assemble(
        IReadOnlyList<SecurityEvidencePathRecord>? paths = null,
        IReadOnlyList<SecurityEvidencePathRankRecord>? ranks = null,
        IReadOnlyList<SecurityEvidencePathSearchCoverageRecord>? coverage = null) =>
        SecurityEvidencePathReportAssembler.Assemble(Snapshot, paths ?? [], [], ranks ?? [], coverage ?? []);

    private static SecurityEvidencePathSearchCoverageRecord Gap(
        SecurityEvidencePathSearchLimitKind kind, int limit, int emitted) => new()
    {
        SnapshotId = Snapshot,
        EngineName = SecurityEvidencePathSearchEngineNames.Privilege,
        LimitKind = kind,
        LimitValue = limit,
        PathsEmitted = emitted,
    };

    private static SecurityEvidencePathRecord ConfirmedPath() => new()
    {
        PathId = PathId,
        SnapshotId = Snapshot,
        PathKind = PathKind.Privilege,
        PathConfidenceBand = PathConfidenceBand.Confirmed,
    };

    private static SecurityEvidencePathRankRecord Rank(Guid snapshot) => new()
    {
        PathId = PathId,
        SnapshotId = snapshot,
        RankOrder = 1,
        RuleVersion = "symbolic-test",
    };

    private static IReadOnlyList<SecurityEvidencePathReportUnevaluatedGroupResponse> Observe(
        string id, SecurityEvidencePathReportResponse report, int ranked, string[] reasons, List<Observation> observations)
    {
        string[] actual = report.UnevaluatedGroups.Select(group => group.ReasonCode).ToArray();
        // This assembler has no validated coverage receipt. Preserve that boundary
        // even when no ranked paths or unevaluated groups are returned.
        if (report.SnapshotId != Snapshot || report.VulnerableAttackPaths.Count != ranked
            || !actual.SequenceEqual(reasons) || report.AnalysisCoverage is not null)
        {
            throw new InvalidOperationException($"Unexpected report classification for {id}.");
        }

        observations.Add(new(id, report.VulnerableAttackPaths.Count, actual, AnalysisCoverageSupplied: false));
        return report.UnevaluatedGroups;
    }

    internal sealed record Observation(
        string CaseId, int RankedPathCount, IReadOnlyList<string> UnevaluatedReasons, bool AnalysisCoverageSupplied);
}
