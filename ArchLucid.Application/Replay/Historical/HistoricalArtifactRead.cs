namespace ArchLucid.Application.Replay.Historical;

public sealed record HistoricalArtifactRead(HistoricalArtifactIdentity Identity, HistoricalArtifactAvailability Availability, Stream? Content);
