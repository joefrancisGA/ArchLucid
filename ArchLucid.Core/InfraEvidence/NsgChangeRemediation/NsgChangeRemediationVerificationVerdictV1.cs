namespace ArchLucid.Core.InfraEvidence.NsgChangeRemediation;

/// <summary>Shared verdict across SecureNow, ArchLucid review, and Ask (no claim upgrades in Ask).</summary>
public sealed class NsgChangeRemediationVerificationVerdictV1
{
    public const string SchemaVersion = "1.0.0";

    public string SchemaVersionValue
    {
        get;
        init;
    } = SchemaVersion;

    public NsgRemediationVerificationClaimStatus RuleReadback
    {
        get;
        init;
    } = NsgRemediationVerificationClaimStatus.Unknown;

    public NsgRemediationVerificationClaimStatus NewConnectionsBlocked
    {
        get;
        init;
    } = NsgRemediationVerificationClaimStatus.Unknown;

    public NsgRemediationVerificationClaimStatus SessionContainment
    {
        get;
        init;
    } = NsgRemediationVerificationClaimStatus.Unknown;

    public bool ConfigurationVerifiedOnly
    {
        get;
        init;
    }

    /// <summary>Operator-facing lines; never implies access termination unless session containment is verified.</summary>
    public IReadOnlyList<string> SummaryLines
    {
        get;
        init;
    } = [];

    public IReadOnlyList<string> MissingEvidenceFollowUps
    {
        get;
        init;
    } = [];

    public IReadOnlyList<string> EvidenceReferences
    {
        get;
        init;
    } = [];
}