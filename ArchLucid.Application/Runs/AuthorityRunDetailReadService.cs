using ArchLucid.Contracts.Runs;
using ArchLucid.Core.DevTesting;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Queries;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.Runs;

/// <inheritdoc cref="IAuthorityRunDetailReadService" />
public sealed class AuthorityRunDetailReadService(
    IScopeContextProvider scopeContextProvider,
    IAuthorityQueryService authorityQueryService,
    IAuthorityRunDetailOperatorEnricher runDetailOperatorEnricher,
    IEffectiveAgentExecutionModeAccessor effectiveAgentExecutionModeAccessor,
    ILogger<AuthorityRunDetailReadService> logger) : IAuthorityRunDetailReadService
{
    private readonly IScopeContextProvider _scopeContextProvider =
        scopeContextProvider ?? throw new ArgumentNullException(nameof(scopeContextProvider));

    private readonly IAuthorityQueryService _authorityQueryService =
        authorityQueryService ?? throw new ArgumentNullException(nameof(authorityQueryService));

    private readonly IAuthorityRunDetailOperatorEnricher _runDetailOperatorEnricher =
        runDetailOperatorEnricher ?? throw new ArgumentNullException(nameof(runDetailOperatorEnricher));

    private readonly IEffectiveAgentExecutionModeAccessor _effectiveAgentExecutionModeAccessor =
        effectiveAgentExecutionModeAccessor ?? throw new ArgumentNullException(nameof(effectiveAgentExecutionModeAccessor));

    private readonly ILogger<AuthorityRunDetailReadService> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    public async Task<RunDetailDto?> GetOperatorRunDetailAsync(Guid runId, CancellationToken cancellationToken = default)
    {
        ScopeContext scope = _scopeContextProvider.GetCurrentScope();
        RunDetailDto? result = await _authorityQueryService
            .GetRunDetailAsync(scope, runId, cancellationToken)
            .ConfigureAwait(false);

        if (result is null)
            return null;

        string? hostMode = _effectiveAgentExecutionModeAccessor.GetEffectiveMode();
        result.ExecutionFlavorBuyerSummary = RunExecutionFlavorSummary.Build(
            result.Run.RealModeFellBackToSimulator,
            hostMode);

        await _runDetailOperatorEnricher
            .EnrichAsync(result, hostMode, cancellationToken)
            .ConfigureAwait(false);

        return result;
    }

    public async Task<RunDetailDto?> GetBuyerSummaryRunDetailAsync(Guid runId, CancellationToken cancellationToken = default)
    {
        ScopeContext scope = _scopeContextProvider.GetCurrentScope();
        RunDetailDto? result = await _authorityQueryService
            .GetRunDetailForBuyerSummaryAsync(scope, runId, cancellationToken)
            .ConfigureAwait(false);

        if (result is null)
            return null;

        await EnrichBuyerSummaryAsync(result, cancellationToken).ConfigureAwait(false);
        return result;
    }

    public async Task EnrichBuyerSummaryAsync(RunDetailDto detail, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(detail);

        string? hostMode = _effectiveAgentExecutionModeAccessor.GetEffectiveMode();
        detail.ExecutionFlavorBuyerSummary = RunExecutionFlavorSummary.Build(
            detail.Run.RealModeFellBackToSimulator,
            hostMode);

        try
        {
            await _runDetailOperatorEnricher
                .EnrichBuyerSummaryAsync(detail, hostMode, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Buyer-summary enrichment failed for run {RunId}; returning unenriched proof projection.",
                detail.Run.RunId);
        }
    }

    public async Task<BuyerRunDetailSummaryDto?> GetBuyerSummaryResponseAsync(
        Guid runId,
        CancellationToken cancellationToken = default)
    {
        RunDetailDto? detail = await GetBuyerSummaryRunDetailAsync(runId, cancellationToken).ConfigureAwait(false);

        return detail is null ? null : MapBuyerSummaryResponse(detail);
    }

    public BuyerRunDetailSummaryDto MapBuyerSummaryResponse(RunDetailDto enrichedBuyerSummaryProjection) =>
        RunDetailBuyerMapper.Map(enrichedBuyerSummaryProjection);

    public async Task<BuyerRunDetailSummaryDto> ToBuyerSummaryResponseAsync(
        RunDetailDto detail,
        CancellationToken cancellationToken = default)
    {
        await EnrichBuyerSummaryAsync(detail, cancellationToken).ConfigureAwait(false);

        return RunDetailBuyerMapper.Map(detail);
    }
}