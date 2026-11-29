using ArchLucid.Core.Analysis.HistoricalImpact;
using ArchLucid.Core.Persistence.ApplicationPorts.HistoricalImpact;
using ArchLucid.Core.Scoping;

using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalImpactProjection;
using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalLineage;

namespace ArchLucid.Application.Analysis.HistoricalImpact;

/// <summary>Internal defect investigation. Does not assess correctness, schedule replay, or authorize caller access.</summary>
public sealed class HistoricalImpactQuery(IHistoricalImpactStore store, IScopeContextProvider scopeProvider)
{
    public sealed record SourceImpact(Guid SourceId, bool HasVerifiedProjection, IReadOnlyList<Impact> Records);
    public sealed record Result(IReadOnlyList<SourceImpact> Sources, Guid? NextAfterSourceId);

    public async Task<Result> InvestigateAsync(ProjectScopeKey scope, Product product, Defect defect, bool includeAll = false,
        Guid? afterSourceId = null, int take = MaxPageSize, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        if (scope != ProjectScopeKey.From(scopeProvider.GetCurrentScope()))
            throw new InvalidOperationException("Historical impact requires the active project scope.");

        var emptyIndex = new HistoricalReverseDependencyIndex(scope, []);
        _ = emptyIndex.Assess(scope, defect, cancellationToken);
        Page page = await store.ReadAsync(scope, product, includeAll ? null : defect, afterSourceId, take, cancellationToken);
        List<SourceImpact> results = new(page.Sources.Count);

        foreach (RetainedSource source in page.Sources)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (source.Projection is not { } projection || projection.SourceId != source.SourceId || projection.Product != product)
            {
                results.Add(new(source.SourceId, false,
                    [new(source.SourceId.ToString("D"), RecordKind.Assessment, ImpactState.UnknownLineage, null)]));
                continue;
            }

            var index = new HistoricalReverseDependencyIndex(scope, projection.Records.Select(record => record.Bind(scope)));
            results.Add(new(source.SourceId, true, index.Assess(scope, defect, cancellationToken)));
        }

        return new(results, page.NextAfterSourceId);
    }
}
