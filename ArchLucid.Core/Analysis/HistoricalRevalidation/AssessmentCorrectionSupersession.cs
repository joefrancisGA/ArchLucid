namespace ArchLucid.Core.Analysis.HistoricalRevalidation;

/// <summary>
/// Append-only supersession metadata for a sealed assessment (FND-110). Never mutates the original record.
/// </summary>
public sealed class AssessmentCorrectionSupersession
{
    public required Guid SupersessionId
    {
        get;
        init;
    }

    public required Guid OriginalAssessmentId
    {
        get;
        init;
    }

    public required Guid CorrectedAssessmentId
    {
        get;
        init;
    }

    public required string OriginalDescriptorSha256
    {
        get;
        init;
    }

    public required string CorrectedOutputSha256
    {
        get;
        init;
    }

    public required string ActorPrincipalId
    {
        get;
        init;
    }

    public required AssessmentCorrectionInvestigationState InvestigationState
    {
        get;
        init;
    }

    public required DateTimeOffset RecordedAtUtc
    {
        get;
        init;
    }

    public Guid? CampaignId
    {
        get;
        init;
    }

    public Guid? SupersessionApprovalId
    {
        get;
        init;
    }
}