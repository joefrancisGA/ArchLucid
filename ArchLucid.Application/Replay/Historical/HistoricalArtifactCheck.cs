namespace ArchLucid.Application.Replay.Historical;

public sealed record HistoricalArtifactCheck(string ArtifactId, HistoricalArtifactRole Role, bool Required,
    HistoricalArtifactAvailability RecordedAvailability, HistoricalArtifactAvailability ObservedAvailability);
