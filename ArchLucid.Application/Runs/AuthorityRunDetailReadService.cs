using ArchLucid.Core.DevTesting;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Queries;

namespace ArchLucid.Application.Runs;

/// <inheritdoc cref="IAuthorityRunDetailReadService" />
public sealed class AuthorityRunDetailReadService(
    IScopeContextProvider scopeContextProvider,
    IAuthorityQueryService authorityQueryService,
    IAuthorityRunDetailOperatorEnricher runDetailOperatorEnricher,
    IEffectiveAgentExecutionModeAccessor effectiveAgentExecutionModeAccessor) : IAuthorityRunDetailReadService
{
    private readonly IScopeContextProvider _scopeContextProvider =
        scopeContextProvider ?? throw new ArgumentNullException(nameof(scopeContextProvider));

    private readonly IAuthorityQueryService _authorityQueryService =
        authorityQueryService ?? throw new ArgumentNullException(nameof(authorityQueryService));

    private readonly IAuthorityRunDetailOperatorEnricher _runDetailOperatorEnricher =
        runDetailOperatorEnricher ?? throw new ArgumentNullException(nameof(runDetailOperatorEnricher));

    private readonly IEffectiveAgentExecutionModeAccessor _effectiveAgentExecutionModeAccessor =
        effectiveAgentExecutionModeAccessor ?? throw new ArgumentNullException(nameof(effectiveAgentExecutionModeAccessor));

    public async Task<RunDetailDto?> GetOperatorRunDetailAsync(Guid runId, CancellationToken cancellationToken = default)
    {
        ScopeContext scope = _scopeContextProvider.GetCurrentScope();
        RunDetailDto? result = await _authorityQueryService
            .GetRunDetailAsync(scope, runId, cancellationToken)
            .ConfigureAwait(false);

        if (result is null)
            return null;

        result.ExecutionFlavorBuyerSummary = RunExecutionFlavorSummary.Build(
            result.Run.RealModeFellBackToSimulator,
            _effectiveAgentExecutionModeAccessor.GetEffectiveMode());

        await _runDetailOperatorEnricher
            .EnrichAsync(result, _effectiveAgentExecutionModeAccessor.GetEffectiveMode(), cancellationToken)
            .ConfigureAwait(false);

        return result;
    }
}