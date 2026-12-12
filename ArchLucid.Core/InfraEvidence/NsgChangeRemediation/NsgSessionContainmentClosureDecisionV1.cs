namespace ArchLucid.Core.InfraEvidence.NsgChangeRemediation;

/// <summary>Finding-disposition boundary for session-containment closure after NSG rule changes.</summary>
public sealed class NsgSessionContainmentClosureDecisionV1
{
    public const string SchemaVersion = "1.0.0";

    public string SchemaVersionValue
    {
        get;
        init;
    } = SchemaVersion;

    public Guid FindingId
    {
        get;
        init;
    }

    public Guid InstanceId
    {
        get;
        init;
    }

    public bool AutomaticClosureAllowed
    {
        get;
        init;
    }

    public string? DenialCode
    {
        get;
        init;
    }

    public string? OperatorMessage
    {
        get;
        init;
    }

    public IReadOnlyList<string> AcceptedEvidenceReferences
    {
        get;
        init;
    } = [];

    public DateTime DecidedUtc
    {
        get;
        init;
    }
}