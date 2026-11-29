namespace ArchLucid.Core.Analysis;

/// <summary>A machine observation for one provider type and declared analytical dimension. No resource names or property values.</summary>
public sealed record CoverageEngineeringSignal(
    string SubjectKey, string Product, string ResourceType, string Dimension, string? EvaluatedDimension, string Observation,
    int? EngineRevision, string Reason, Guid AssessmentId, Guid EvidenceArtifactId, DateTime ObservedUtc,
    int? TriageSeverity = null);
