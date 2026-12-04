namespace ArchLucid.Contracts.Analysis;

/// <summary>A recorded resource/dimension outcome. A null findings count is unverified, not zero.</summary>
public sealed record ResourceAnalysisCoverageRow(
    string ResourceId, string ResourceName, string ResourceType, string? Dimension, string State,
    string Reason, int? FindingCount, string? Engine, int? EngineRevision)
{
    /// <summary>Two exact stored property rows for an unresolved same-snapshot conflict. Not proof of effective configuration.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public AzureStorageConflictEvidence? AzureStorageConflict { get; init; }
}

/// <summary>Property row locators within the enclosing evidence artifact, not independently timed sources.</summary>
public sealed record AzureStorageConflictEvidence(Guid TruePropertyRowId, Guid FalsePropertyRowId);
