using ArchLucid.Application.Bootstrap;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Pilots;
using ArchLucid.Core.Diagnostics;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.Pilots;

/// <inheritdoc cref = "IRecentPilotRunDeltasService"/>
/// <remarks>
///     Filters <see cref = "IRunDetailQueryService.ListRunSummariesAsync"/> to runs in
///     <see cref="ArchitectureRunStatus.Committed"/> status so the panel never advertises an aggregate that mixes
///     in-flight and committed runs. Candidate detail and projection attempts are bounded by
///     <see cref = "IRecentPilotRunDeltasService.MaxCount"/> even when recent runs are unavailable.
/// </remarks>
public sealed class RecentPilotRunDeltasService(
    IRunDetailQueryService runDetailQueryService,
    IPilotRunDeltaComputer pilotRunDeltaComputer,
    ILogger<RecentPilotRunDeltasService> logger) : IRecentPilotRunDeltasService
{
    private readonly ILogger<RecentPilotRunDeltasService> _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    private readonly IPilotRunDeltaComputer _pilotRunDeltaComputer = pilotRunDeltaComputer ?? throw new ArgumentNullException(nameof(pilotRunDeltaComputer));
    private readonly IRunDetailQueryService _runDetailQueryService = runDetailQueryService ?? throw new ArgumentNullException(nameof(runDetailQueryService));

    /// <inheritdoc/>
    public async Task<RecentPilotRunDeltasResponse> GetRecentDeltasAsync(int count, CancellationToken cancellationToken = default)
    {
        int requested = Math.Clamp(count, IRecentPilotRunDeltasService.MinCount, IRecentPilotRunDeltasService.MaxCount);
        IReadOnlyList<RunSummary> all = await _runDetailQueryService.ListRunSummariesAsync(cancellationToken);
        IEnumerable<RunSummary> candidates = all
            .Where(IsCommitted)
            .OrderByDescending(r => r.CompletedUtc ?? r.CreatedUtc)
            .ThenByDescending(r => r.RunId, StringComparer.Ordinal)
            .Take(IRecentPilotRunDeltasService.MaxCount);
        List<RecentPilotRunDeltaSummaryResponse> rows = [];

        foreach (RunSummary summary in candidates)
        {
            if (rows.Count >= requested)
                break;

            cancellationToken.ThrowIfCancellationRequested();
            RecentPilotRunDeltaSummaryResponse? row = await TryProjectAsync(summary, cancellationToken);

            if (row is not null)
                rows.Add(row);
        }

        double? medianFindings = ComputeMedian(rows.Select(r => (double)r.TotalFindings));
        double? medianSeconds = ComputeMedian(rows.Where(r => r.TimeToCommittedManifestTotalSeconds is { } s && double.IsFinite(s) && s >= 0)
            .Select(r => r.TimeToCommittedManifestTotalSeconds!.Value));
        double? medianLlm = ComputeMedian(
            rows.Where(r => r.LlmCallCountResolved && r.LlmCallCount is not null).Select(r => (double)r.LlmCallCount!.Value));

        return new RecentPilotRunDeltasResponse
        {
            Items = rows,
            RequestedCount = requested,
            ReturnedCount = rows.Count,
            MedianLlmCallCount = medianLlm,
            MedianTotalFindings = medianFindings,
            MedianTimeToCommittedManifestTotalSeconds = medianSeconds
        };
    }

    private static bool IsCommitted(RunSummary r)
    {
        return string.Equals(r.Status, nameof(ArchitectureRunStatus.Committed), StringComparison.OrdinalIgnoreCase);
    }

    private async Task<RecentPilotRunDeltaSummaryResponse?> TryProjectAsync(RunSummary summary, CancellationToken cancellationToken)
    {
        try
        {
            ArchitectureRunDetail? detail =
                await _runDetailQueryService.GetRunDetailForRoiAsync(summary.RunId, cancellationToken);

            if (detail is null)
                return null;
            PilotRunDeltas deltas = await _pilotRunDeltaComputer.ComputeAsync(detail, cancellationToken);
            int totalFindings = deltas.FindingsBySeverity.Sum(p => p.Value);
            bool isDemo = deltas.IsDemoTenant || ContosoRetailDemoIdentifiers.IsDemoRunId(summary.RunId) ||
                          ContosoRetailDemoIdentifiers.IsDemoRequestId(summary.RequestId);
            return new RecentPilotRunDeltaSummaryResponse
            {
                RunId = summary.RunId,
                RequestId = summary.RequestId,
                RunCreatedUtc = deltas.RunCreatedUtc,
                ManifestCommittedUtc = deltas.ManifestCommittedUtc,
                TimeToCommittedManifestTotalSeconds = deltas.TimeToCommittedManifest?.TotalSeconds,
                TotalFindings = totalFindings,
                TopFindingSeverity = deltas.TopFindingSeverity,
                LlmCallCount = deltas.LlmCallCountResolved ? deltas.LlmCallCount : null,
                LlmCallCountResolved = deltas.LlmCallCountResolved,
                IsDemoTenant = isDemo
            };
        }
        catch (Exception ex)when (ex is not OperationCanceledException)
        {
            _logger.LogWarningWithSanitizedUserArg(ex,
                "Recent pilot run deltas: skipping run {RunId} because the per-run delta projection failed.", summary.RunId);
            return null;
        }
    }

    /// <summary>
    ///     Population median (linear-interpolation midpoint for even sample size) — keeps the headline stable
    ///     when one outlier run dominates a small window. Returns <see langword="null"/> on an empty source.
    /// </summary>
    internal static double? ComputeMedian(IEnumerable<double> values)
    {
        double[] sorted = values.OrderBy(v => v).ToArray();

        if (sorted.Length == 0)
            return null;
        int mid = sorted.Length / 2;
        return sorted.Length % 2 == 1 ? sorted[mid] : (sorted[mid - 1] + sorted[mid]) / 2.0;
    }
}
