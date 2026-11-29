namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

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
    public string? SettingsSha256 { get; init; }
    public string? AlgorithmSetVersion { get; init; }
    public Guid? PriorSnapshotId { get; init; }
    public string? PriorPathReceiptSha256 { get; init; }
}
