namespace ArchLucid.Contracts.Analysis;

/// <summary>A recorded resource/dimension outcome. A null findings count is unverified, not zero.</summary>
public sealed record ResourceAnalysisCoverageRow(
    string ResourceId, string ResourceName, string ResourceType, string? Dimension, string State,
    string Reason, int? FindingCount, string? Engine, int? EngineRevision);
