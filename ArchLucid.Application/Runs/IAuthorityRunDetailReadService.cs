using ArchLucid.Persistence.Queries;

namespace ArchLucid.Application.Runs;

/// <summary>
///     Product-facing authority run detail reads under <c>/v1/runs/*</c>: persistence aggregate plus
///     operator enrichment (TB-106). Callers should use this instead of composing
///     <see cref="ArchLucid.Persistence.Queries.IAuthorityQueryService" /> and
///     <see cref="IAuthorityRunDetailOperatorEnricher" /> separately.
/// </summary>
public interface IAuthorityRunDetailReadService
{
    /// <summary>
    ///     Loads <see cref="RunDetailDto" /> for operator surfaces: scoped authority hydrate, execution-flavor
    ///     summary, and architecture-pipeline enrichment (results, LLM cost, trust, explainability).
    /// </summary>
    Task<RunDetailDto?> GetOperatorRunDetailAsync(Guid runId, CancellationToken cancellationToken = default);
}