using ArchLucid.Application.Common;
using ArchLucid.Application.Replay.Historical.Execution;
using ArchLucid.Core.Analysis.HistoricalRevalidation;
using ArchLucid.Core.Persistence.ApplicationPorts.HistoricalRevalidation;
using ArchLucid.Core.Scoping;

using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalImpactProjection;
using static ArchLucid.Core.Analysis.HistoricalRevalidation.HistoricalCampaign;

namespace ArchLucid.Application.Replay.Historical.Campaigns;

/// <summary>
/// Admits campaigns from a confirmed global product defect. Replay resolution and archive retention stay closed
/// until those authorities exist.
/// </summary>
public sealed class HistoricalProductDefectCampaignAuthority(IHistoricalProductDefectStore defects, IActorContext actors)
    : IHistoricalCampaignAuthority
{
    public async ValueTask<IHistoricalCampaignAuthority.AdmissionEvidence?> AuthorizeAsync(
        ProjectScopeKey project,
        Guid defectId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(project);
        HistoricalProductDefectRecord? row = await defects.ReadAsync(defectId, cancellationToken);

        if (row is null || row.Status != HistoricalProductDefectStatus.Confirmed)
            return null;

        string actor = actors.GetActorId();

        if (!IsIdentity(actor) || actor.Length > 128)
            return null;

        Defect defect = new(
            row.DefectId,
            new ArchLucid.Core.Analysis.HistoricalImpact.HistoricalLineage.Defect(
                row.ComponentKind,
                row.ComponentId,
                row.AffectedVersions,
                row.AffectedSha256Digests),
            row.Severity,
            row.CorrectedVersion,
            row.CorrectedSha256);
        return new IHistoricalCampaignAuthority.AdmissionEvidence(actor, defect);
    }

    public ValueTask<Priority?> ReadPriorityAsync(
        ProjectScopeKey project,
        Defect defect,
        Product product,
        Guid sourceId,
        CancellationToken cancellationToken) =>
        default;

    public ValueTask<IHistoricalCampaignAuthority.SourceEvidence?> ResolveReplayAsync(
        ProjectScopeKey project,
        Plan plan,
        Item item,
        CancellationToken cancellationToken) =>
        default;

    public ValueTask<Guid?> RetainCorrectedOutputAsync(
        ProjectScopeKey project,
        Plan plan,
        Item item,
        IHistoricalCampaignAuthority.SourceEvidence source,
        RecordedReplayWorkerOutput corrected,
        string outputSha256,
        CancellationToken cancellationToken) =>
        default;
}
