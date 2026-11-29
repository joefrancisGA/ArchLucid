namespace ArchLucid.Application.Replay.Historical;

/// <summary>Integrity and artifact readiness only. Never an assertion about replay equivalence or historical correctness.</summary>
public sealed record HistoricalReplayAssessment(HistoricalReplayMode Mode, HistoricalReplayReadiness Status, string? DescriptorSha256,
    HistoricalCoverage SourceCoverage, IReadOnlyList<HistoricalArtifactCheck> Artifacts, IReadOnlyList<HistoricalReplayIssue> Issues);
