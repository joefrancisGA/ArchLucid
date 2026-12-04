using ArchLucid.Application.Replay.Historical.Execution;
using ArchLucid.Application.Replay.Historical.Retention;
using ArchLucid.Core.Scoping;

using static ArchLucid.Core.Analysis.HistoricalRevalidation.HistoricalCampaign;

namespace ArchLucid.Application.Replay.Historical.Campaigns;

/// <summary>
/// Adapter over the operator's authorized defect registry and archive. Requests contain IDs, never caller-supplied
/// attestations, image IDs, priorities, artifact readers, or permissions.
/// </summary>
public interface IHistoricalCampaignAuthority
{
    public sealed record AdmissionEvidence(string ActorId, Defect Defect);
    public sealed record SourceEvidence(HistoricalReplayTrust Trust, HistoricalReplayDescriptor Descriptor,
        HistoricalRetentionGrant Grant, GovernedHistoricalReplayReader Artifacts, RecordedReplayImage CorrectedImage,
        IReadOnlyDictionary<string, string> StageToIndexedRecord, byte[]? CorrectedInput = null);

    ValueTask<AdmissionEvidence?> AuthorizeAsync(ProjectScopeKey project, Guid defectId, CancellationToken cancellationToken);
    ValueTask<Priority?> ReadPriorityAsync(ProjectScopeKey project, Defect defect,
        ArchLucid.Core.Analysis.HistoricalImpact.HistoricalImpactProjection.Product product, Guid sourceId,
        CancellationToken cancellationToken);
    ValueTask<SourceEvidence?> ResolveReplayAsync(ProjectScopeKey project, Plan plan, Item item, CancellationToken cancellationToken);

    public sealed record SupersessionApproval(Guid ApprovalId, ProjectScopeKey Project, Guid CampaignId,
        Guid OriginalAssessmentId, Guid VerifiedCorrectionReference, string OriginalDescriptorSha256,
        string CorrectedOutputSha256, DateTimeOffset ApprovedUtc);

    /// <summary>Read the independent, current approval record. A verified replay alone never constitutes approval.</summary>
    ValueTask<SupersessionApproval?> ReadApprovedSuccessorAsync(ProjectScopeKey project, Guid campaignId,
        Guid originalAssessmentId, Guid verifiedCorrectionReference, CancellationToken cancellationToken) =>
        default;

    public sealed record CorrectionHistoryEdge(Guid CampaignId, Guid PredecessorAssessmentId, string PredecessorContentSha256);
    public sealed record CorrectionHistoryEvidence(ProjectScopeKey Project, Guid OriginalAssessmentId,
        string OriginalContentSha256, string EvidenceRevision, bool Complete, IReadOnlyList<CorrectionHistoryEdge> Edges);

    /// <summary>
    /// Resolve bounded authorized history and content bindings from the governed archive. Complete means the
    /// approval index had no omitted edges, and its revision must change on any relevant approval or custody change.
    /// A caller cannot supply these claims to the coordinator. No provider means history is unverified.
    /// </summary>
    ValueTask<CorrectionHistoryEvidence?> ReadApprovedHistoryAsync(ProjectScopeKey project, Guid originalAssessmentId,
        CancellationToken cancellationToken) => default;

    /// <summary>
    /// Retain corrected output in the existing governed archive under the campaign item, never under the source run.
    /// The write is idempotent by project, campaign, item and digest. Return an opaque UUID (not a URL), or null if
    /// storage authority, retention and erasure coverage cannot be verified. May not return access credentials.
    /// </summary>
    ValueTask<Guid?> RetainCorrectedOutputAsync(ProjectScopeKey project, Plan plan, Item item, SourceEvidence source,
        RecordedReplayWorkerOutput corrected, string outputSha256, CancellationToken cancellationToken);
}
