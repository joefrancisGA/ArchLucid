using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using ArchLucid.Core.Diagnostics;
using ArchLucid.Core.Resilience;

using Microsoft.Extensions.Options;

using ArchLucid.Core.Agents;

namespace ArchLucid.AgentRuntime.Quality;

/// <summary>Uses a shared control-plane transaction for observations and quarantine admission.</summary>
public sealed class DurableProviderQualityMonitor(
    IOptions<ProviderQualityOptions> options,
    IProviderQualityStateStore store,
    TimeProvider? clock = null) : IProviderQualityMonitor
{
    public async Task<ProviderQualityAdmission> AdmitAsync(
        string? providerId, string? modelId, CancellationToken cancellationToken)
    {
        if (!options.Value.Enabled || !options.Value.EnforceQuarantine)
            return new ProviderQualityAdmission(true, false, null, null, null);

        long started = Stopwatch.GetTimestamp();
        ProviderQualityAdmission result = await ExecuteAsync(ProviderQualityKey.Create(providerId, modelId, null),
            state => state.Admit(providerId, modelId), cancellationToken).ConfigureAwait(false);
        ArchLucidInstrumentation.RecordProviderQualityAdmission(
            result.Allowed, result.RecoveryProbe, Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        return result;
    }

    public async Task<ProviderQualityRecordResult> RecordAsync(
        ProviderQualityAdjudication sample, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(sample);
        long started = Stopwatch.GetTimestamp();
        var recorded = await ExecuteAsync(sample.Key, state =>
        {
            var result = state.Record(sample, out var acceptedLabel, out var probeMilliseconds);
            return (Result: result, AcceptedLabel: acceptedLabel, ProbeMilliseconds: probeMilliseconds);
        }, cancellationToken).ConfigureAwait(false);

        // Record only the outcome returned by a successful store operation. A retried
        // transaction callback has no measurement side effects.
        ArchLucidInstrumentation.RecordProviderQualityUpdate(recorded.AcceptedLabel, recorded.Result.Transition,
            Stopwatch.GetElapsedTime(started).TotalMilliseconds, recorded.ProbeMilliseconds);
        return recorded.Result;
    }

    public Task<bool> SetOperatorOverrideAsync(
        ProviderQualityKey key, TimeSpan? duration, Guid auditEventId, CancellationToken cancellationToken) =>
        ExecuteAsync(key, state => state.SetOperatorOverride(key, duration, auditEventId), cancellationToken);

    public Task BindRecoveryTraceAsync(
        ProviderQualityKey key, Guid leaseId, string traceId, CancellationToken cancellationToken) =>
        ExecuteAsync(key, state => state.BindRecoveryTrace(key, leaseId, traceId), cancellationToken);

    private Task<TResult> ExecuteAsync<TResult>(
        ProviderQualityKey key, Func<ProviderQualityMonitor, TResult> action, CancellationToken cancellationToken)
    {
        string deploymentKey = Convert.ToHexString(SHA256.HashData(
            Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new[] { key.ProviderId, key.ModelId }))));
        return store.UpdateAsync(deploymentKey, payload =>
        {
            ProviderQualityMonitor state = new(options, clock);
            state.ImportState(payload);
            string before = state.ExportState();
            TResult result = action(state);
            string after = state.ExportState();
            return (string.Equals(after, before, StringComparison.Ordinal) ? null : after, result);
        }, cancellationToken);
    }
}
