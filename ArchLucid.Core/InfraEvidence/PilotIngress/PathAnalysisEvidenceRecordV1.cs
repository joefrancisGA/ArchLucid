namespace ArchLucid.Core.InfraEvidence.PilotIngress;

/// <summary>Typed path-analysis evidence for SecureNow ingress closure pilot (FND-200).</summary>
public sealed class PathAnalysisEvidenceRecordV1
{
    public const string SchemaVersion = "1.0.0";

    public string SchemaVersionValue
    {
        get;
        init;
    } = SchemaVersion;

    public Guid TenantId
    {
        get;
        init;
    }

    public Guid WorkspaceId
    {
        get;
        init;
    }

    public Guid ProjectId
    {
        get;
        init;
    }

    public Guid FindingId
    {
        get;
        init;
    }

    public PilotIngressPathIdentityV1 IngressPathIdentity
    {
        get;
        init;
    } = new();

    public Guid AnalysisSnapshotId
    {
        get;
        init;
    }

    public string? AnalysisRunId
    {
        get;
        init;
    }

    public DateTime ObservationUtc
    {
        get;
        init;
    }

    public PathAnalysisCompletionStateV1 Completion
    {
        get;
        init;
    }

    public PathAnalysisResultV1 Result
    {
        get;
        init;
    }

    public bool EvidenceFresh
    {
        get;
        init;
    }

    public IReadOnlyList<string> EvidenceReferences
    {
        get;
        init;
    } = [];
}