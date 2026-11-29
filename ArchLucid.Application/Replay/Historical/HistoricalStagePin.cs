namespace ArchLucid.Application.Replay.Historical;

public sealed record HistoricalStagePin(string StageId, HistoricalStageKind Kind, HistoricalCoverage Coverage,
    DateTimeOffset? RecordedUtc, IReadOnlyList<string> Dependencies, HistoricalAcceptedAttempt? AcceptedAttempt);
