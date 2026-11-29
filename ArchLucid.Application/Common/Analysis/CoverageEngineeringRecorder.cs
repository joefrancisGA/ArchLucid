using ArchLucid.Contracts.Analysis;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.Persistence.ApplicationPorts.AnalysisRecovery;
using ArchLucid.Core.Scoping;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.Common.Analysis;

/// <summary>Consumes already-sealed analysis evidence, never read-side guesses or customer-environment changes.</summary>
public sealed class CoverageEngineeringRecorder(ICoverageEngineeringRepository repository, ILogger<CoverageEngineeringRecorder> logger)
{
    public async Task TryObserveAsync(ProjectScopeKey scope, string product, Guid assessmentId, DateTime observedUtc,
        ResourceAnalysisCoverageDetail? coverage, CancellationToken ct)
    {
        if (coverage is null || ct.IsCancellationRequested)
            return;

        // Engineering notifications must not change a finalized assessment or its remaining execution budget.
        foreach (var signal in CoverageEngineeringSignalPolicy.Create(product, assessmentId, observedUtc, coverage))
        {
            try
            {
                await repository.ObserveAsync(scope, signal, ct);
            }
            catch (Exception ex) when (ex is SqlException or TimeoutException or OperationCanceledException)
            {
                logger.LogWarning("The scoped coverage engineering observation was not recorded.");
                return;
            }
        }
    }
}
