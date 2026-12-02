using System.Diagnostics;

using ArchLucid.Core.Agents;
using ArchLucid.Core.Diagnostics;

namespace ArchLucid.AgentRuntime.Quality;

/// <summary>Observes the monitor boundary without exporting evidence or tagging any provider, model, or tenant.</summary>
internal static class ProviderQualityOperationTelemetry
{
    internal const string Admission = "admit";
    internal const string Adjudication = "adjudicate";

    private static bool IsEnabled =>
        ArchLucidLlmMeters.ProviderQualityOperations.Enabled ||
        ArchLucidLlmMeters.ProviderQualityOperationDuration.Enabled;

    internal static string AdmissionOutcome(ProviderQualityAdmission result) =>
        !result.Allowed ? "blocked" : result.RecoveryProbe ? "recovery_probe" : "allowed";

    internal static string AdjudicationOutcome(ProviderQualityRecordResult result) => result.Transition switch
    {
        "quarantined" => "quarantined",
        "recovered" => "recovered",
        "reopened" => "reopened",
        _ => "processed",
    };

    internal static TResult Measure<TResult>(
        string operation, Func<TResult> action, Func<TResult, string> outcome, CancellationToken cancellationToken)
    {
        if (!IsEnabled)
            return action();

        long started = Stopwatch.GetTimestamp();
        string status = "error";
        try
        {
            TResult result = action();
            status = outcome(result);
            return result;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            status = "canceled";
            throw;
        }
        finally
        {
            Publish("process", operation, status, started);
        }
    }

    internal static Task<TResult> MeasureDurableAsync<TResult>(
        string operation, Func<Task<TResult>> action, Func<TResult, string> outcome, CancellationToken cancellationToken) =>
        IsEnabled ? CaptureDurableAsync(operation, action, outcome, cancellationToken) : action();

    private static async Task<TResult> CaptureDurableAsync<TResult>(
        string operation, Func<Task<TResult>> action, Func<TResult, string> outcome, CancellationToken cancellationToken)
    {
        long started = Stopwatch.GetTimestamp();
        string status = "error";
        try
        {
            TResult result = await action().ConfigureAwait(false);
            status = outcome(result);
            return result;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            status = "canceled";
            throw;
        }
        finally
        {
            Publish("durable", operation, status, started);
        }
    }

    private static void Publish(string backend, string operation, string outcome, long started)
    {
        double durationMs = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
        var tags = new TagList
        {
            { "backend", backend },
            { "operation", operation },
            { "outcome", outcome },
        };
        try
        {
            ArchLucidLlmMeters.ProviderQualityOperations.Add(1, in tags);
            ArchLucidLlmMeters.ProviderQualityOperationDuration.Record(durationMs, in tags);
        }
        catch (Exception)
        {
            // A failing synchronous meter listener must not change an admission or mask a store failure.
        }
    }
}
