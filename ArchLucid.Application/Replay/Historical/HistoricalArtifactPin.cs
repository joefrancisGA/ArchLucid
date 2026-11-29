namespace ArchLucid.Application.Replay.Historical;

public sealed record HistoricalArtifactPin(string ArtifactId, HistoricalArtifactRole Role, string Schema,
    string? StageId, string? AttemptId, string? Sha256, long? Length, DateTimeOffset? CapturedUtc,
    HistoricalArtifactAvailability RecordedAvailability, HistoricalRequiredModes AdditionalRequirements);
