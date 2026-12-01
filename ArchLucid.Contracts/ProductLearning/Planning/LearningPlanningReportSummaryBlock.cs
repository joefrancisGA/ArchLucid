namespace ArchLucid.Contracts.ProductLearning.Planning;

/// <summary>Theme, plan, and evidence-link totals for the bounded planning report.</summary>
public sealed class LearningPlanningReportSummaryBlock
{
    public int ThemeCount
    {
        get;
        init;
    }

    public int PlanCount
    {
        get;
        init;
    }

    public int TotalThemeEvidenceSignals
    {
        get;
        init;
    }

    public int TotalLinkedSignalsAcrossPlans
    {
        get;
        init;
    }

    public int? MaxPlanPriorityScore
    {
        get;
        init;
    }
}
