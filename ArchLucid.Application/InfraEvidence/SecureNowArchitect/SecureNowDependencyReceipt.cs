namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>Witness for an exact complete search domain, including an empty path set and optional coverage gaps.</summary>
internal sealed record SecureNowDependencyReceipt(int Schema, Guid SnapshotId, string Evidence, string Configuration, string Paths,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    bool? ResourceAnalysisCoverageIncomplete = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    Guid? ResourceAnalysisCoverageModuleBuildId = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    string? ResourceAnalysisCoverageDigest = null)
{
    internal const int CurrentSchema = 3;
}
