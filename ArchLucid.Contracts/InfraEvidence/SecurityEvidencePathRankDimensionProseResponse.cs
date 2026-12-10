namespace ArchLucid.Contracts.InfraEvidence;

public sealed class SecurityEvidencePathRankDimensionProseResponse
{
    public string TechnicalExposure
    {
        get;
        init;
    } = string.Empty;

    public string PrivilegeDepth
    {
        get;
        init;
    } = string.Empty;

    public string BlastRadius
    {
        get;
        init;
    } = string.Empty;

    public string BusinessConsequence
    {
        get;
        init;
    } = string.Empty;

    public string ConfidenceBand
    {
        get;
        init;
    } = string.Empty;

    public string Overall
    {
        get;
        init;
    } = string.Empty;
}