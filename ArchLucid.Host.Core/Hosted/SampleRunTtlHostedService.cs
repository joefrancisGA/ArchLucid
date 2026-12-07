using ArchLucid.Core.Configuration;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace ArchLucid.Host.Core.Hosted;

/// <summary>
///     Leader-elected daily loop that hard-deletes <c>dbo.Runs</c> rows with <c>IsSample = 1</c> past
///     <see cref="SampleRunPurgeOptions.TtlDays" /> (OS-1b).
/// </summary>
public sealed class SampleRunTtlHostedService(
    IServiceScopeFactory scopeFactory,
    IOptionsMonitor<SampleRunPurgeOptions> optionsMonitor,
    ILogger<SampleRunTtlHostedService> logger,
    HostLeaderElectionCoordinator electionCoordinator) : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory =
        scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));

    private readonly IOptionsMonitor<SampleRunPurgeOptions> _optionsMonitor =
        optionsMonitor ?? throw new ArgumentNullException(nameof(optionsMonitor));

    private readonly ILogger<SampleRunTtlHostedService> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    private readonly HostLeaderElectionCoordinator _electionCoordinator =
        electionCoordinator ?? throw new ArgumentNullException(nameof(electionCoordinator));

    /// <inheritdoc />
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        return _electionCoordinator.RunLeaderWorkWhenEnabledAsync(
            _optionsMonitor.CurrentValue.Enabled,
            LogDisabled,
            HostElectionLeaseNames.SampleRunTtlPurge,
            LoopAsync,
            stoppingToken);
    }

    private void LogDisabled() =>
        _logger.LogInformation("Sample run TTL purge worker is disabled via configuration.");

    private async Task LoopAsync(CancellationToken leaderToken)
    {
        while (!leaderToken.IsCancellationRequested)
        {
            SampleRunPurgeOptions opts = _optionsMonitor.CurrentValue;
            TimeSpan delay = TimeSpan.FromHours(Math.Clamp(opts.IntervalHours, 1, 168));

            if (opts.Enabled)
            {
                await SampleRunPurgeBackgroundWork.RunTtlPassAsync(
                    _scopeFactory,
                    _optionsMonitor,
                    _logger,
                    leaderToken);
            }

            try
            {
                await Task.Delay(delay, leaderToken);
            }
            catch (OperationCanceledException) when (leaderToken.IsCancellationRequested)
            {
                break;
            }
        }
    }
}
