using ArchLucid.Application.Analysis;
using ArchLucid.Contracts.Analysis;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

public interface IPrivilegePathEngine
{
    Task<PrivilegePathEngineResult> RunAsync(
        ScopeContext scope,
        Guid snapshotId,
        string actorId,
        CancellationToken cancellationToken = default,
        SecureNowArchitectEngineRunScope? runScope = null,
        PrivilegePathEngineOptions? options = null);
}

public sealed class PrivilegePathEngineResult : ISecureNowRecoveryStageOutput
{
    public bool Succeeded
    {
        get;
        init;
    }

    public string? ErrorMessage
    {
        get;
        init;
    }

    /// <summary>Observed paths remain valid, but absence of further paths is not established.</summary>
    public bool IdentityEvidenceIncomplete { get; init; }

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public bool? ResourceAnalysisCoverageIncomplete { get; init; }

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? ResourceAnalysisCoverageModuleBuildId { get; init; }

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? ResourceAnalysisCoverageDigest { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    internal ResourceAnalysisCoverageDetail? ResourceCoverageDetail { get; init; }

    ResourceAnalysisCoverageDetail? ISecureNowRecoveryStageOutput.ResourceCoverageDetail => ResourceCoverageDetail;

    bool ISecureNowRecoveryStageOutput.IsCurrentCoverageBuild =>
        ResourceAnalysisCoverageModuleBuildId == FourRealityDriftResourceCoverage.ModuleBuildId;

    public int PathsDiscovered
    {
        get;
        init;
    }

    public int PathsPersisted
    {
        get;
        init;
    }

    public int FindingsIngested
    {
        get;
        init;
    }

    public int FindingsDeduplicated
    {
        get;
        init;
    }
}
