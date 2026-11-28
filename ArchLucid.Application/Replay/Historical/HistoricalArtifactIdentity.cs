namespace ArchLucid.Application.Replay.Historical;

public sealed record HistoricalArtifactIdentity(HistoricalRunIdentity Run, string ArtifactId, HistoricalArtifactRole Role,
    string Schema, string? StageId, string? AttemptId);
