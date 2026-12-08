using System.Diagnostics.Metrics;

using ArchLucid.AgentRuntime.Quality;
using ArchLucid.Core.Agents;
using ArchLucid.Core.Diagnostics;
using ArchLucid.Core.Resilience;

using Microsoft.Extensions.Options;

namespace ArchLucid.AgentRuntime.Tests.Quality;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class DurableProviderQualityTelemetryTests
{
    [Fact]
    public async Task Records_durable_outcomes_without_duplicate_samples_or_private_tags()
    {
        List<Measurement> measurements = [];
        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, current) =>
        {
            if (instrument.Meter.Name == ArchLucidInstrumentation.MeterName &&
                instrument.Name.StartsWith("archlucid.provider_quality.", StringComparison.Ordinal))
                current.EnableMeasurementEvents(instrument);
        };
        listener.SetMeasurementEventCallback<long>((instrument, value, tags, _) =>
            measurements.Add(new(instrument.Name, value, tags.ToArray())));
        listener.SetMeasurementEventCallback<double>((instrument, value, tags, _) =>
            measurements.Add(new(instrument.Name, value, tags.ToArray())));
        listener.Start();

        var clock = new FixtureClock();
        var store = new FixtureStore();
        var monitor = new DurableProviderQualityMonitor(Options.Create(new ProviderQualityOptions
        {
            Enabled = true, EnforceQuarantine = true, MinimumIndependentKnownSamples = 5, QuarantineSeconds = 30,
        }), store, clock);
        var key = ProviderQualityKey.Create("fixture-provider", "fixture-model", "fixture-version");
        for (int index = 0; index < 5; index++)
            await monitor.RecordAsync(Sample($"observed-{index}", ProviderQualityLabel.Contradicted), CancellationToken.None);
        await monitor.RecordAsync(Sample("observed-0", ProviderQualityLabel.Contradicted), CancellationToken.None);
        Assert.False((await monitor.AdmitAsync(key.ProviderId, key.ModelId, CancellationToken.None)).Allowed);

        clock.Advance(TimeSpan.FromSeconds(31));
        var probe = await monitor.AdmitAsync(key.ProviderId, key.ModelId, CancellationToken.None);
        Assert.True(probe.Allowed && probe.RecoveryProbe);
        await monitor.BindRecoveryTraceAsync(key, Assert.IsType<Guid>(probe.RecoveryLeaseId), "bound-trace", CancellationToken.None);
        clock.Advance(TimeSpan.FromMilliseconds(1_250));
        var restored = await monitor.RecordAsync(Sample("recovery", ProviderQualityLabel.Supported, "bound-trace"),
            CancellationToken.None);
        Assert.Equal("recovered", restored.Transition);
        Assert.True((await monitor.AdmitAsync(key.ProviderId, key.ModelId, CancellationToken.None)).Allowed);

        Assert.Equal(5, measurements.Count(row => row.Name.EndsWith(".observations", StringComparison.Ordinal)
                                                 && row.Outcome == "contradicted"));
        Assert.Single(measurements, row => row.Name.EndsWith(".observations", StringComparison.Ordinal)
                                           && row.Outcome == "supported");
        Assert.Equal(new[] { "blocked", "probe", "allowed" },
            measurements.Where(row => row.Name.EndsWith(".admission.duration", StringComparison.Ordinal))
                        .Select(row => row.Outcome));
        Assert.Equal(new[] { "quarantined", "recovered" },
            measurements.Where(row => row.Name.EndsWith(".transitions", StringComparison.Ordinal))
                        .Select(row => row.Outcome));
        var elapsed = Assert.Single(measurements, row => row.Name.EndsWith(".recovery_probe.duration", StringComparison.Ordinal));
        Assert.Equal(1_250d, elapsed.Value);
        Assert.Equal("recovered", elapsed.Outcome);
        Assert.All(measurements.SelectMany(row => row.Tags), tag =>
        {
            Assert.Equal("outcome", tag.Key);
            Assert.Contains(Assert.IsType<string>(tag.Value),
                new[] { "contradicted", "supported", "blocked", "probe", "allowed", "quarantined", "recovered" });
        });

        int before = measurements.Count;
        store.Fail = true;
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            monitor.RecordAsync(Sample("failed-write", ProviderQualityLabel.Supported), CancellationToken.None));
        Assert.Equal(before, measurements.Count);

        ProviderQualityAdjudication Sample(string id, ProviderQualityLabel label, string? trace = null) =>
            new(id, key, label, 1, true, "fixture-independent-adjudicator", clock.GetUtcNow(), trace);
    }

    private sealed record Measurement(string Name, double Value, KeyValuePair<string, object?>[] Tags)
    {
        public string? Outcome => Tags.SingleOrDefault().Value as string;
    }

    private sealed class FixtureClock : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan amount) => _now += amount;
    }

    private sealed class FixtureStore : IProviderQualityStateStore
    {
        private string? _state;
        internal bool Fail { get; set; }

        public Task<TResult> UpdateAsync<TResult>(
            string deploymentKey, Func<string?, (string? Replacement, TResult Result)> update, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (replacement, result) = update(_state);

            if (Fail)
                return Task.FromException<TResult>(new InvalidOperationException("fixture commit failed"));
            _state = replacement ?? _state;
            return Task.FromResult(result);
        }
    }
}
