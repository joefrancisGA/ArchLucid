using ArchLucid.Application.InfraEvidence;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.Persistence.ApplicationPorts.HistoricalImpact;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Audit;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;
using ArchLucid.Persistence.Queries;

using Microsoft.Extensions.Logging;

using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalImpactProjection;

namespace ArchLucid.Application.Analysis.HistoricalImpact;

/// <summary>Trusted internal ingestion and backfill. Reads retained evidence only and never rewrites historical outputs.</summary>
public sealed class HistoricalImpactCapture(
    IHistoricalImpactStore index,
    IScopeContextProvider scopeProvider,
    IAuthorityQueryService runs,
    IManifestHashService hashes,
    IAnalysisRecoveryRepository checkpoints,
    SecureNowDependencyInputs secureNow,
    ISecureNowAnalysisRecoveryJobs jobs,
    IAuditRepository audit,
    ILogger<HistoricalImpactCapture> logger)
{
    private readonly AuthorityHistoricalImpactProjection authorityProjection = new(runs, hashes, checkpoints, audit);
    private readonly SecureNowHistoricalImpactProjection secureNowProjection = new(secureNow, jobs);

    public sealed record BackfillResult(Guid? NextAfterSourceId, int Created, int AlreadyCurrent, int Unavailable, int Conflicts);

    public async Task<BackfillResult> BackfillAsync(Product product, Guid? afterSourceId,
        int take, CancellationToken cancellationToken)
    {
        ScopeContext scope = scopeProvider.GetCurrentScope();
        var key = ProjectScopeKey.From(scope);
        var page = await index.ReadAsync(key, product, null, afterSourceId, take, cancellationToken);
        int[] outcomes = new int[Enum.GetValues<WriteResult>().Length];

        foreach (RetainedSource source in page.Sources)
        {
            var outcome = source.Projection is not null ? WriteResult.AlreadyCurrent
                : await CaptureAsync(scope, product, source.SourceId, cancellationToken);
            outcomes[(int)outcome]++;
        }

        return new(page.NextAfterSourceId, outcomes[(int)WriteResult.Created], outcomes[(int)WriteResult.AlreadyCurrent],
            outcomes[(int)WriteResult.SourceUnavailable], outcomes[(int)WriteResult.Conflict]);
    }

    /// <summary>Best-effort hook after existing publication. A failed index write cannot change the source outcome.</summary>
    public async Task CapturePublishedAsync(Product product, Guid sourceId, CancellationToken cancellationToken)
    {
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        budget.CancelAfter(TimeSpan.FromSeconds(5));

        try
        {
            var result = await CaptureAsync(scopeProvider.GetCurrentScope(), product, sourceId, budget.Token);

            if (result == WriteResult.Conflict)
                logger.LogWarning("Historical impact projection conflict for {Product} source {SourceId}.", product, sourceId);
        }
        catch (Exception error) when (error is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Historical impact capture deferred for {Product} source {SourceId}. Error={ErrorType}.",
                product, sourceId, error.GetType().Name);
        }
    }

    private async Task<WriteResult> CaptureAsync(ScopeContext scope, Product product, Guid sourceId, CancellationToken ct)
    {
        var key = ProjectScopeKey.From(scope);
        Source? projection = product switch
        {
            Product.Authority => await authorityProjection.ReadAsync(scope, sourceId, ct),
            Product.SecureNow => await secureNowProjection.ReadAsync(scope, sourceId, ct),
            _ => throw new ArgumentOutOfRangeException(nameof(product))
        };

        if (projection is null || projection.Records.Count > MaxRecords)
            return WriteResult.SourceUnavailable;

        return await index.AppendAsync(key, projection, ct);
    }
}
