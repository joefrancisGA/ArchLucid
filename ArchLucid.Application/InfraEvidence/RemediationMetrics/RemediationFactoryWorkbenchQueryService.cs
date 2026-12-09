using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Application.InfraEvidence.RemediationWaves;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.RemediationMetrics;

public sealed class RemediationWaveProgressSummary
{
    public Guid WaveId
    {
        get;
        init;
    }

    public string Name
    {
        get;
        init;
    } = string.Empty;

    public RemediationWaveStatus Status
    {
        get;
        init;
    }

    public int MemberCount
    {
        get;
        init;
    }

    public int? TargetSize
    {
        get;
        init;
    }
}

public sealed class RemediationFactoryWorkbenchSummary
{
    public RemediationFactoryMetrics FactoryMetrics
    {
        get;
        init;
    } = null!;

    public IReadOnlyDictionary<string, int> OpenInstancesByStatus
    {
        get;
        init;
    } = new Dictionary<string, int>();

    public IReadOnlyList<RemediationWaveProgressSummary> Waves
    {
        get;
        init;
    } = [];

    public RemediationPortfolioAdvisory? PortfolioAdvisory { get; init; }

    public RemediationSecondOrderPlanningAdvisory? SecondOrderPlanningAdvisory { get; init; }
}

public interface IRemediationFactoryWorkbenchQueryService
{
    Task<RemediationFactoryWorkbenchSummary> GetSummaryAsync(
        ScopeContext scope,
        CancellationToken cancellationToken = default);
}

public sealed class RemediationFactoryWorkbenchQueryService(
    IRemediationFactoryMetricsService metricsService,
    IProjectScopedRemediationInstanceRepository instanceRepository,
    IRemediationWaveService waveService,
    RemediationPortfolioWorkbenchAdvisory? portfolioAdvisory = null,
    RemediationSecondOrderWorkbenchAdvisory? secondOrderAdvisory = null) : IRemediationFactoryWorkbenchQueryService
{
    public async Task<RemediationFactoryWorkbenchSummary> GetSummaryAsync(
        ScopeContext scope,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        RemediationFactoryMetrics metrics = await metricsService.GetMetricsAsync(scope, cancellationToken);

        ProjectScopeKey projectScope = scope.ToProjectScopeKey();
        IReadOnlyDictionary<string, int> openInstancesByStatus =
            await instanceRepository.CountOpenInstancesByStatusInScopeAsync(projectScope, cancellationToken);

        IReadOnlyList<RemediationWaveRecord> waves = await waveService.ListWavesAsync(scope, cancellationToken);
        IReadOnlyDictionary<Guid, int> memberCounts =
            await waveService.GetMemberCountsByScopeAsync(scope, cancellationToken);
        List<RemediationWaveProgressSummary> waveSummaries = [];

        foreach (RemediationWaveRecord wave in waves.OrderByDescending(item => item.UpdatedUtc))
        {
            waveSummaries.Add(new RemediationWaveProgressSummary
            {
                WaveId = wave.WaveId,
                Name = wave.Name,
                Status = wave.Status,
                MemberCount = memberCounts.TryGetValue(wave.WaveId, out int memberCount) ? memberCount : 0,
                TargetSize = wave.TargetSize,
            });
        }

        return new RemediationFactoryWorkbenchSummary
        {
            FactoryMetrics = metrics,
            OpenInstancesByStatus = openInstancesByStatus,
            Waves = waveSummaries,
            PortfolioAdvisory = portfolioAdvisory is null ? null
                : await portfolioAdvisory.ReadAsync(projectScope, cancellationToken),
            SecondOrderPlanningAdvisory = secondOrderAdvisory is null ? null
                : await secondOrderAdvisory.ReadAsync(projectScope, cancellationToken),
        };
    }
}
