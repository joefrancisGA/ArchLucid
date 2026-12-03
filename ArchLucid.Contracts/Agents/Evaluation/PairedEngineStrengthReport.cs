namespace ArchLucid.Contracts.Agents.Evaluation;

public sealed class PairedEngineStrengthReport
{
    public string CohortVersion
    {
        get;
        init;
    } = string.Empty;

    public int MinimumCasesRequired
    {
        get;
        init;
    }

    public int CaseCount
    {
        get;
        init;
    }

    public bool CandidateStrongerThanBaseline
    {
        get;
        init;
    }

    public string ConfidenceOrInconclusiveStatus
    {
        get;
        init;
    } = string.Empty;

    public IReadOnlyList<PairedEngineStrengthCaseResult> Cases
    {
        get;
        init;
    } = [];
}