namespace ArchLucid.Contracts.InfraEvidence;

public sealed class AdaptiveAnalysisBudgetTraceEntry
{
    public string BranchKey
    {
        get;
        init;
    } = string.Empty;

    public AdaptiveAnalysisExtensionReason Reason
    {
        get;
        init;
    }

    public int BudgetConsumedUnits
    {
        get;
        init;
    }

    public bool Extended
    {
        get;
        init;
    }

    public string StopOrCoverageStatement
    {
        get;
        init;
    } = string.Empty;
}