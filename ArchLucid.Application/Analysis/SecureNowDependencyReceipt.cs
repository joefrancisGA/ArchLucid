namespace ArchLucid.Application.Analysis;

/// <summary>Witness for search domain, coverage gaps, and historical impact pins.</summary>
internal sealed record SecureNowDependencyReceipt(int Schema, Guid SnapshotId, string Evidence, string Configuration, string Paths,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    bool? ResourceAnalysisCoverageIncomplete = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    Guid? ResourceAnalysisCoverageModuleBuildId = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    string? ResourceAnalysisCoverageDigest = null)
{
    internal const int CurrentSchema = 3;
    // Only a server-side producer may attach independently attributable retained observations.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public SecureNowRetainedContradictionReference? ContradictionReview { get; init; }

    public string? SettingsSha256 { get; init; }
    public string? AlgorithmSetVersion { get; init; }
    public Guid? PriorSnapshotId { get; init; }
    public string? PriorPathReceiptSha256 { get; init; }
}

internal sealed record SecureNowRetainedContradictionReference(Guid AssessmentId, Guid EvidenceArtifactId, string Digest);
