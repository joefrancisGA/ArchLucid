using ArchLucid.Application.Analysis;
using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.AgentEvaluation;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Diagnostics;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ArchLucid.Application.Agents;

/// <inheritdoc cref="IAgentConfidenceCalibrationService" />
public sealed class AgentConfidenceCalibrationService(
    IAgentResultRepository agentResultRepository,
    IAgentResultEnrichmentRepository agentResultEnrichmentRepository,
    IScopeContextProvider scopeContextProvider,
    IAgentConfidenceCalibrator calibrator,
    IOptions<AgentConfidenceCalibrationOptions> options,
    ILogger<AgentConfidenceCalibrationService> logger) : IAgentConfidenceCalibrationService
{
    private readonly IAgentResultRepository _agentResultRepository =
        agentResultRepository ?? throw new ArgumentNullException(nameof(agentResultRepository));

    private readonly IAgentResultEnrichmentRepository _agentResultEnrichmentRepository =
        agentResultEnrichmentRepository ?? throw new ArgumentNullException(nameof(agentResultEnrichmentRepository));

    private readonly IScopeContextProvider _scopeContextProvider =
        scopeContextProvider ?? throw new ArgumentNullException(nameof(scopeContextProvider));

    private readonly IAgentConfidenceCalibrator _calibrator =
        calibrator ?? throw new ArgumentNullException(nameof(calibrator));

    private readonly AgentConfidenceCalibrationOptions _options =
        (options ?? throw new ArgumentNullException(nameof(options))).Value;

    private readonly ILogger<AgentConfidenceCalibrationService> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    /// <inheritdoc />
    public async Task ApplyCalibratedConfidenceForRunAsync(string runId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(runId);

        if (!_options.Enabled)
            return;

        cancellationToken.ThrowIfCancellationRequested();

        ScopeContext scope = _scopeContextProvider.GetCurrentScope();
        string canonicalRunId = AnalysisRunIdCanonicalization.CanonicalRunIdForLookup(runId);
        IReadOnlyList<AgentResult> results = await AnalysisRunIdCanonicalization.LoadAgentResultsByRunIdAsync(
                _agentResultRepository,
                scope,
                canonicalRunId,
                useRollupProjection: false,
                cancellationToken)
            .ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();

        foreach (AgentResult result in results)
        {
            if (result is null)
                continue;

            AgentType agentType = AgentResultEnvelopeAgentTypeResolver.ResolveAgentType(result);

            double calibrated = await _calibrator
                .CalibrateAsync(agentType, result.Confidence, cancellationToken)
                .ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();

            await _agentResultEnrichmentRepository
                .UpsertCalibratedConfidenceAsync(result.ResultId, calibrated, cancellationToken)
                .ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
        }

        if (_logger.IsEnabled(LogLevel.Debug))
            logger.LogDebug(
                "Applied calibrated confidence for RunId={RunId} on {Count} agent results.",
                LogSanitizer.Sanitize(runId),
                results.Count);
    }
}
