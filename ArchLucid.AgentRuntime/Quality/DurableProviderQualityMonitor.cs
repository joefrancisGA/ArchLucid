using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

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
    public Task<ProviderQualityAdmission> AdmitAsync(
        string? providerId, string? modelId, CancellationToken cancellationToken)
    {
        if (!options.Value.Enabled || !options.Value.EnforceQuarantine)
        {
            return ProviderQualityOperationTelemetry.MeasureDurableAsync(
                ProviderQualityOperationTelemetry.Admission,
                () => Task.FromResult(new ProviderQualityAdmission(true, false, null, null, null)),
                static _ => "not_enforcing",
                cancellationToken);
        }

        return ProviderQualityOperationTelemetry.MeasureDurableAsync(
            ProviderQualityOperationTelemetry.Admission,
            () => ExecuteAsync(ProviderQualityKey.Create(providerId, modelId, null),
                state => state.Admit(providerId, modelId), cancellationToken),
            ProviderQualityOperationTelemetry.AdmissionOutcome,
            cancellationToken);
    }

    public Task<ProviderQualityRecordResult> RecordAsync(
        ProviderQualityAdjudication sample, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(sample);
        return ProviderQualityOperationTelemetry.MeasureDurableAsync(
            ProviderQualityOperationTelemetry.Adjudication,
            () => ExecuteAsync(sample.Key, state => state.Record(sample), cancellationToken),
            ProviderQualityOperationTelemetry.AdjudicationOutcome,
            cancellationToken);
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
