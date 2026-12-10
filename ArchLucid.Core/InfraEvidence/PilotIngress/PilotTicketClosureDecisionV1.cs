namespace ArchLucid.Core.InfraEvidence.PilotIngress;

/// <summary>Persisted automatic-closure decision for the ingress pilot (FND-201).</summary>
public sealed class PilotTicketClosureDecisionV1
{
    public const string SchemaVersion = "1.0.0";

    public string SchemaVersionValue
    {
        get;
        init;
    } = SchemaVersion;

    public string RuleVersion
    {
        get;
        init;
    } = PilotIngressClosureRuleVersion.Current;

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

    public PilotIngressPathIdentityV1 OriginalIngressPathIdentity
    {
        get;
        init;
    } = new();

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