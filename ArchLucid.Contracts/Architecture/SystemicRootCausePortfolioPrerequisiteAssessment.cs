namespace ArchLucid.Contracts.Architecture;

public sealed class SystemicRootCausePortfolioPrerequisiteAssessment
{
    public string PortfolioActionId
    {
        get;
        set;
    } = string.Empty;

    public string Requirement
    {
        get;
        set;
    } = string.Empty;

    public string State
    {
        get;
        set;
    } = "Unknown";

    public string? EvidenceId
    {
        get;
        set;
    }
}