using System.Diagnostics.Metrics;

using ArchLucid.Core.Agents;

namespace ArchLucid.Core.Diagnostics;

public static partial class ArchLucidInstrumentation
{
    private static readonly Histogram<double> ProviderQualityAdmissionDuration =
        ArchLucidAppMeter.Instance.CreateHistogram<double>("archlucid.provider_quality.admission.duration", "ms");
    private static readonly Histogram<double> ProviderQualityUpdateDuration =
        ArchLucidAppMeter.Instance.CreateHistogram<double>("archlucid.provider_quality.update.duration", "ms");
    private static readonly Histogram<double> ProviderQualityProbeDuration =
        ArchLucidAppMeter.Instance.CreateHistogram<double>("archlucid.provider_quality.recovery_probe.duration", "ms");
    private static readonly Counter<long> ProviderQualityObservations =
        ArchLucidAppMeter.Instance.CreateCounter<long>("archlucid.provider_quality.observations");
    private static readonly Counter<long> ProviderQualityTransitions =
        ArchLucidAppMeter.Instance.CreateCounter<long>("archlucid.provider_quality.transitions");

    /// <summary>Records a completed durable admission without deployment or tenant identifiers.</summary>
    public static void RecordProviderQualityAdmission(bool allowed, bool probe, double milliseconds)
    {
        try
        {
            ProviderQualityAdmissionDuration.Record(milliseconds,
                new KeyValuePair<string, object?>("outcome", !allowed ? "blocked" : probe ? "probe" : "allowed"));
        }
        catch (Exception)
        {
            // A synchronous metric listener must not change a committed admission.
        }
    }

    /// <summary>Records a committed durable quality update using bounded outcomes only.</summary>
    public static void RecordProviderQualityUpdate(
        ProviderQualityLabel? acceptedLabel, string? transition, double milliseconds, double? probeMilliseconds)
    {
        try
        {
            ProviderQualityUpdateDuration.Record(milliseconds);
            if (acceptedLabel is { } label)
            {
                string outcome = label switch
                {
                    ProviderQualityLabel.Supported => "supported",
                    ProviderQualityLabel.Unsupported => "unsupported",
                    ProviderQualityLabel.Contradicted => "contradicted",
                    _ => "unknown",
                };
                ProviderQualityObservations.Add(1, new KeyValuePair<string, object?>("outcome", outcome));
            }

            if (transition is "quarantined" or "reopened" or "recovered")
                ProviderQualityTransitions.Add(1, new KeyValuePair<string, object?>("outcome", transition));

            if (probeMilliseconds is { } elapsed && (transition is "recovered" or "reopened"))
                ProviderQualityProbeDuration.Record(elapsed, new KeyValuePair<string, object?>("outcome", transition));
        }
        catch (Exception)
        {
            // A synchronous metric listener must not change an already committed outcome.
        }
    }
}
