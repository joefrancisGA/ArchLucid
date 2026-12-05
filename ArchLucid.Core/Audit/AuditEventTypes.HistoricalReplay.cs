namespace ArchLucid.Core.Audit;

public static partial class AuditEventTypes
{
    public const string HistoricalCampaignAdmitted = "HistoricalReplay.CampaignAdmitted";
    public const string HistoricalCampaignItemCompleted = "HistoricalReplay.CampaignItemCompleted";
    public const string HistoricalCampaignItemEscalated = "HistoricalReplay.CampaignItemEscalated";

    public const string HistoricalRecordedReplayCompleted = "HistoricalReplay.RecordedReplayCompleted";
    public const string HistoricalIndependentAssuranceCompleted = "HistoricalReplay.IndependentAssuranceCompleted";
    public const string HistoricalReplayArtifactErased = "HistoricalReplay.ArtifactErased";
    public const string HistoricalReplayArtifactVerifiedForUse = "HistoricalReplay.ArtifactVerifiedForUse";

    public const string AssessmentCorrectionSupersessionRecorded = "HistoricalReplay.AssessmentCorrectionSupersessionRecorded";
}
