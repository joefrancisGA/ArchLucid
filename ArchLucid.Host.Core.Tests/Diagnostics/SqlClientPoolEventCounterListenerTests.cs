using System.Diagnostics.Tracing;

using ArchLucid.Host.Core.Diagnostics;

namespace ArchLucid.Host.Core.Tests.Diagnostics;

[CollectionDefinition("SQL pool counter tests", DisableParallelization = true)]
public sealed class SqlPoolCounterTestCollection;

[Collection("SQL pool counter tests")]
[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class SqlClientPoolEventCounterListenerTests
{
    [Fact]
    public async Task Counter_subscription_collects_active_and_free_samples()
    {
        SqlClientMetrics.UpdateActiveConnections(0);
        SqlClientMetrics.UpdateIdleConnections(0);
        try
        {
            using FixtureCounterSource source = new();
            using SqlClientPoolEventCounterListener listener = new(source);

            Assert.Equal("1", source.ReportingInterval);

            using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(5));
            while (SqlClientMetrics.GetActiveConnections() != 12 || SqlClientMetrics.GetIdleConnections() != 8)
                await Task.Delay(25, timeout.Token);
        }
        finally
        {
            SqlClientMetrics.UpdateActiveConnections(0);
            SqlClientMetrics.UpdateIdleConnections(0);
        }
    }

    [Fact]
    public void Counter_payload_maps_pool_counts_without_treating_connection_rates_as_counts()
    {
        SqlClientMetrics.UpdateActiveConnections(0);
        SqlClientMetrics.UpdateIdleConnections(0);
        try
        {
            Report("number-of-active-connections", 11d);
            Report("number-of-free-connections", 6d);
            Report("active-hard-connections", 17d);
            Report("soft-connects", 100d);

            Assert.Equal(11, SqlClientMetrics.GetActiveConnections());
            Assert.Equal(6, SqlClientMetrics.GetIdleConnections());
        }
        finally
        {
            SqlClientMetrics.UpdateActiveConnections(0);
            SqlClientMetrics.UpdateIdleConnections(0);
        }

        static void Report(string name, double mean) =>
            SqlClientPoolEventCounterListener.RecordCounterPayload(new Dictionary<string, object>
            {
                ["Name"] = name,
                ["Mean"] = mean,
            });
    }

    [EventSource(Name = "ArchLucid.Tests.SqlClientPoolFixture")]
    private sealed class FixtureCounterSource : EventSource
    {
        private readonly PollingCounter _used;
        private readonly PollingCounter _available;

        public FixtureCounterSource()
        {
            _used = new PollingCounter("number-of-active-connections", this, static () => 12);
            _available = new PollingCounter("number-of-free-connections", this, static () => 8);
        }

        public string? ReportingInterval { get; private set; }

        protected override void OnEventCommand(EventCommandEventArgs command)
        {
            if (command.Command == EventCommand.Enable
                && command.Arguments?.TryGetValue("EventCounterIntervalSec", out string? interval) == true)
            {
                ReportingInterval = interval;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _used.Dispose();
                _available.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
