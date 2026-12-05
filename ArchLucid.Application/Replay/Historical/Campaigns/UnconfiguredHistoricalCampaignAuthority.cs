using ArchLucid.Application.Replay.Historical.Execution;
using ArchLucid.Core.Scoping;

using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalImpactProjection;
using static ArchLucid.Core.Analysis.HistoricalRevalidation.HistoricalCampaign;

namespace ArchLucid.Application.Replay.Historical.Campaigns;

/// <summary>
/// Default host adapter (FND-108): selective historical revalidation stays off until a concrete operator registry
/// and corrected-image catalog replace this registration.
/// </summary>
public sealed class UnconfiguredHistoricalCampaignAuthority : IHistoricalCampaignAuthority
{
    public ValueTask<IHistoricalCampaignAuthority.AdmissionEvidence?> AuthorizeAsync(ProjectScopeKey project, Guid defectId,
        CancellationToken cancellationToken) =>
        default;

    public ValueTask<Priority?> ReadPriorityAsync(ProjectScopeKey project, Defect defect, Product product, Guid sourceId,
        CancellationToken cancellationToken) =>
        default;

    public ValueTask<IHistoricalCampaignAuthority.SourceEvidence?> ResolveReplayAsync(ProjectScopeKey project, Plan plan, Item item,
        CancellationToken cancellationToken) =>
        default;

    public ValueTask<IHistoricalCampaignAuthority.SupersessionApproval?> ReadApprovedSuccessorAsync(ProjectScopeKey project,
        Guid campaignId, Guid originalAssessmentId, Guid verifiedCorrectionReference, CancellationToken cancellationToken) =>
        default;

    public ValueTask<Guid?> RetainCorrectedOutputAsync(ProjectScopeKey project, Plan plan, Item item,
        IHistoricalCampaignAuthority.SourceEvidence source, RecordedReplayWorkerOutput corrected, string outputSha256,
        CancellationToken cancellationToken) =>
        default;
}