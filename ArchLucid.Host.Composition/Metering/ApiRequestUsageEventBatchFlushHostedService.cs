using ArchLucid.Core.Metering;
using ArchLucid.Persistence.Metering;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ArchLucid.Host.Composition.Metering;

/// <summary>
///     Drains <see cref="ApiRequestUsageEventBuffer" /> on a timer and persists batches (TB-582).
/// </summary>
public sealed class ApiRequestUsageEventBatchFlushHostedService(
    ApiRequestUsageEventBuffer buffer,
    IServiceScopeFactory scopeFactory,
    IOptionsMonitor<MeteringOptions> meteringOptions,
    ILogger<ApiRequestUsageEventBatchFlushHostedService> logger) : BackgroundService
{
    private readonly ApiRequestUsageEventBuffer _buffer =
        buffer ?? throw new ArgumentNullException(nameof(buffer));

    private readonly ILogger<ApiRequestUsageEventBatchFlushHostedService> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    private readonly IOptionsMonitor<MeteringOptions> _meteringOptions =
        meteringOptions ?? throw new ArgumentNullException(nameof(meteringOptions));

    private readonly IServiceScopeFactory _scopeFactory =
        scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            MeteringOptions options = _meteringOptions.CurrentValue;
            options.Normalize();

            if (!options.Enabled)
            {
                await FlushPendingAsync(options.ApiRequestBatchMaxSize, stoppingToken, drainRemainingAfterBatchFailure: false)
                    .ConfigureAwait(false);
                await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken).ConfigureAwait(false);
                continue;
            }

            TimeSpan interval = TimeSpan.FromSeconds(options.ApiRequestBatchFlushIntervalSeconds);

            using PeriodicTimer timer = new(interval);

            while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
            {
                options = _meteringOptions.CurrentValue;
                options.Normalize();

                if (!options.Enabled)
                {
                    await FlushPendingAsync(options.ApiRequestBatchMaxSize, stoppingToken, drainRemainingAfterBatchFailure: false)
                    .ConfigureAwait(false);

                    break;
                }

                await FlushPendingAsync(options.ApiRequestBatchMaxSize, stoppingToken, drainRemainingAfterBatchFailure: false)
                    .ConfigureAwait(false);
            }
        }
    }

    /// <inheritdoc />
    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        // The periodic flush may requeue its in-flight batch when cancellation is observed.
        // Let that finish before taking the last snapshot of the single-reader buffer.
        await base.StopAsync(cancellationToken).ConfigureAwait(false);
        if (cancellationToken.IsCancellationRequested)
            return;

        try
        {
            MeteringOptions options = _meteringOptions.CurrentValue;
            options.Normalize();

            await FlushPendingAsync(
                    options.ApiRequestBatchMaxSize,
                    cancellationToken,
                    drainRemainingAfterBatchFailure: true)
                .ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            if (_logger.IsEnabled(LogLevel.Warning))

                _logger.LogWarning(ex, "Final API usage metering batch flush failed during shutdown.");
        }
    }

    private async Task FlushPendingAsync(int maxBatchSize, CancellationToken ct, bool drainRemainingAfterBatchFailure)
    {
        int safeMax = Math.Clamp(maxBatchSize, 1, 500);
        List<UsageEvent> pending = [];

        while (_buffer.TryDequeue(out UsageEvent? usageEvent))
            pending.Add(usageEvent);

        if (pending.Count == 0)
            return;

        for (int index = 0; index < pending.Count; index += safeMax)
        {
            int count = Math.Min(safeMax, pending.Count - index);
            List<UsageEvent> batch = pending.GetRange(index, count);

            try
            {
                if (!await PersistOrReturnAsync(batch, ct).ConfigureAwait(false))
                {
                    if (!drainRemainingAfterBatchFailure)
                    {
                        RequeueSnapshotTail(pending, index + count);

                        return;
                    }
                }
            }
            catch (OperationCanceledException)
            {
                RequeueSnapshotTail(pending, index + count);

                throw;
            }
        }
    }

    private void RequeueSnapshotTail(List<UsageEvent> pending, int startIndex)
    {
        if (startIndex < pending.Count)
            ReturnBatchToBuffer(pending.GetRange(startIndex, pending.Count - startIndex));
    }

    /// <summary>
    ///     Dequeue already removed these events. A failed persist has to put them back or the next
    ///     interval cannot retry and API usage is undercounted.
    /// </summary>
    private async Task<bool> PersistOrReturnAsync(List<UsageEvent> batch, CancellationToken ct)
    {
        try
        {
            bool persisted = await TryPersistBatchAsync(batch, ct).ConfigureAwait(false);

            if (!persisted)
            {
                ReturnBatchToBuffer(batch);
            }

            return persisted;
        }
        catch (OperationCanceledException)
        {
            ReturnBatchToBuffer(batch);

            throw;
        }
    }

    private void ReturnBatchToBuffer(IReadOnlyList<UsageEvent> batch)
    {
        foreach (UsageEvent usageEvent in batch)
        {
            _buffer.Requeue(usageEvent);
        }
    }

    private async Task<bool> TryPersistBatchAsync(IReadOnlyList<UsageEvent> batch, CancellationToken ct)
    {
        try
        {
            using IServiceScope scope = _scopeFactory.CreateScope();
            IUsageMeteringService metering = scope.ServiceProvider.GetRequiredService<IUsageMeteringService>();

            await metering.RecordBatchAsync(batch, ct).ConfigureAwait(false);

            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {

            if (_logger.IsEnabled(LogLevel.Warning))

                _logger.LogWarning(ex, "API usage metering batch flush failed for {EventCount} events.", batch.Count);

            return false;
        }
    }
}
