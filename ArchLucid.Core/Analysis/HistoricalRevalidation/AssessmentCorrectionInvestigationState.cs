namespace ArchLucid.Core.Analysis.HistoricalRevalidation;

/// <summary>Separates sealed originals, pending investigation, and confirmed supersession authority.</summary>
public enum AssessmentCorrectionInvestigationState
{
    OriginalSealed,
    InvestigationPending,
    ConfirmedInvalidity,
    ApprovedSuccessor,
}