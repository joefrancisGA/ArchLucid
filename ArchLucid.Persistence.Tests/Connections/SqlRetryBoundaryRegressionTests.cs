using ArchLucid.Persistence.Connections;

using Microsoft.Extensions.Logging;

using Polly;

namespace ArchLucid.Persistence.Tests.Connections;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class SqlRetryBoundaryRegressionTests
{
    [Fact]
    public void Delay_from_maximum_normalized_options_can_be_scheduled_by_the_runtime_timer()
    {
        SqlOpenResilienceOptions options = new() { MaxRetryAttempts = int.MaxValue, BaseDelayMilliseconds = int.MaxValue };
        options.Normalize();

        TimeSpan delay = SqlOpenRetryDelayCalculator.Calculate(
            options.MaxRetryAttempts,
            TimeSpan.FromMilliseconds(options.BaseDelayMilliseconds), 0);

        // Check the real timer's accepted range without waiting for the delay.
        using ITimer timer = TimeProvider.System.CreateTimer(static _ => { }, null, delay, Timeout.InfiniteTimeSpan);
        Assert.True(delay > TimeSpan.Zero);
    }

    [Fact]
    public void Jitter_span_at_high_attempts_remains_representable_for_the_random_range()
    {
        SqlOpenResilienceOptions options = new() { MaxRetryAttempts = int.MaxValue, BaseDelayMilliseconds = int.MaxValue };
        options.Normalize();
        double exponentialBase = options.BaseDelayMilliseconds * Math.Pow(2, options.MaxRetryAttempts - 1);

        int span = SqlOpenRetryDelayCalculator.ComputeJitterSpanMilliseconds(exponentialBase);

        Assert.InRange(span, 1, int.MaxValue - 1);
    }

    [Fact]
    public async Task First_scheduled_retry_is_numbered_one_in_the_log()
    {
        RetryLogger logger = new();
        ResiliencePipeline pipeline = SqlOpenResilienceDefaults.BuildSqlOpenRetryPipeline(logger, 1, TimeSpan.Zero);
        int calls = 0;

        await pipeline.ExecuteAsync(_ =>
        {
            if (++calls == 1)
                throw new TimeoutException("Temporary connection delay.");

            return ValueTask.CompletedTask;
        }, CancellationToken.None);

        Assert.Equal(2, calls);
        Assert.Contains("scheduling retry 1", Assert.Single(logger.Warnings), StringComparison.Ordinal);
    }

    private sealed class RetryLogger : ILogger
    {
        public List<string> Warnings { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel == LogLevel.Warning;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel))
                Warnings.Add(formatter(state, exception));
        }
    }
}
