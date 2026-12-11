using ArchLucid.Contracts.Runs;
using ArchLucid.Persistence.Queries;

namespace ArchLucid.Application.Runs;

/// <summary>
///     Product-facing authority run detail reads: persistence hydrate plus TB-106 enrichment. Callers should use
///     this instead of composing <see cref="ArchLucid.Persistence.Queries.IAuthorityQueryService" /> and
///     <see cref="IAuthorityRunDetailOperatorEnricher" /> separately.
/// </summary>
public interface IAuthorityRunDetailReadService
{
    /// <summary>
    ///     Loads <see cref="RunDetailDto" /> for operator surfaces (<c>GET /v1/runs/{runId}</c>): full authority
    ///     hydrate, execution-flavor summary, and architecture-pipeline enrichment.
    /// </summary>
    Task<RunDetailDto?> GetOperatorRunDetailAsync(Guid runId, CancellationToken cancellationToken = default);

    /// <summary>
    ///     TB-930 buyer-summary projection plus execution-flavor and fail-soft buyer enrichment (TB-283 proof DTO
    ///     inputs). Does not load context/graph bodies or operator results.
    /// </summary>
    Task<RunDetailDto?> GetBuyerSummaryRunDetailAsync(Guid runId, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Applies execution-flavor and buyer enrichment to an already-loaded buyer-summary projection (page bundles
    ///     that run sealed-manifest guards before enriching).
    /// </summary>
    Task EnrichBuyerSummaryAsync(RunDetailDto detail, CancellationToken cancellationToken = default);

    /// <summary>
    ///     TB-930 buyer projection load plus enrichment, mapped to <see cref="BuyerRunDetailSummaryDto" /> when callers do
    ///     not need an intermediate sealed-manifest guard on <see cref="RunDetailDto" />.
    /// </summary>
    Task<BuyerRunDetailSummaryDto?> GetBuyerSummaryResponseAsync(Guid runId, CancellationToken cancellationToken = default);

    /// <summary>Maps an enriched buyer-summary projection to the TB-283 proof DTO (default-deny).</summary>
    BuyerRunDetailSummaryDto MapBuyerSummaryResponse(RunDetailDto enrichedBuyerSummaryProjection);

    /// <summary>
    ///     Enriches an already-guarded buyer-summary projection and maps to <see cref="BuyerRunDetailSummaryDto" />.
    /// </summary>
    Task<BuyerRunDetailSummaryDto> ToBuyerSummaryResponseAsync(RunDetailDto detail, CancellationToken cancellationToken = default);
}