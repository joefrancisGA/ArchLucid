using ArchLucid.Application.Analysis.HistoricalImpact;
using ArchLucid.Core.Analysis.HistoricalImpact;
using ArchLucid.Core.Scoping;

using static ArchLucid.Core.Analysis.HistoricalRevalidation.HistoricalCampaign;
using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalLineage;

namespace ArchLucid.Application.Replay.Historical.Campaigns;

internal sealed class HistoricalCampaignPlanBuilder(HistoricalImpactQuery impact, IHistoricalCampaignAuthority authority)
{
    internal async Task<Plan> BuildAsync(ProjectScopeKey project, Request request,
        IHistoricalCampaignAuthority.AdmissionEvidence authorized, DateTimeOffset admittedUtc, CancellationToken ct)
    {
        List<Item> candidates = [];
        bool truncated = false;

        // Bound each product separately so a large inventory in one product cannot starve the other.
        foreach (var product in Enum.GetValues<HistoricalImpactProjection.Product>())
        {
            Guid? cursor = null;
            int left = request.SourceLimit;

            do
            {
                var page = await impact.InvestigateAsync(project, product, authorized.Defect.Signature,
                    afterSourceId: cursor, take: Math.Min(left, HistoricalImpactProjection.MaxPageSize), cancellationToken: ct);
                left -= page.Sources.Count;
                cursor = page.NextAfterSourceId;

                foreach (var row in page.Sources)
                {
                    ct.ThrowIfCancellationRequested();
                    var exposure = row.Records.Select(record => record.State).DefaultIfEmpty(ImpactState.UnknownLineage).Max();
                    if (exposure == ImpactState.DemonstrablyUnaffected ||
                        await authority.ReadPriorityAsync(project, authorized.Defect, product, row.SourceId, ct) is not { } priority)
                        continue;

                    var stages = row.Records.Where(record => record.Kind == RecordKind.StageOutput).ToArray();
                    bool overBudget = stages.Length > MaxRecordsPerItem ||
                        stages.Any(stage => stage.RecordId.Length > 256);
                    candidates.Add(new(Guid.NewGuid(), product, row.SourceId, exposure, priority,
                        overBudget ? [] : stages.Where(stage => stage.State == ImpactState.ConfirmedExposure)
                            .Select(stage => stage.RecordId).Order(StringComparer.Ordinal).ToArray(),
                        overBudget ? [] : stages.Where(stage => stage.State == ImpactState.DemonstrablyUnaffected)
                            .Select(stage => stage.RecordId).Order(StringComparer.Ordinal).ToArray(),
                        overBudget));
                }
            } while (cursor is not null && left > 0);

            truncated |= cursor is not null;
        }

        var ranked = candidates.OrderByDescending(item => item.Priority.CriticalExposure)
            .ThenByDescending(item => item.Priority.CustomerDecisionAffected)
            .ThenBy(item => item.Priority.DecisionDeadlineUtc ?? DateTimeOffset.MaxValue)
            .ThenByDescending(item => Urgency(item.Exposure))
            .ThenBy(item => item.Product).ThenBy(item => item.SourceId)
            .Take(request.ItemLimit).ToArray();
        return new(request, authorized.Defect, authorized.ActorId, admittedUtc, ranked, truncated,
            candidates.Count > request.ItemLimit);
    }

    private static int Urgency(ImpactState state) => state switch
    {
        ImpactState.ConfirmedExposure => 3,
        ImpactState.UnknownLineage => 2,
        ImpactState.PotentiallyAffected => 1,
        _ => 0
    };
}
