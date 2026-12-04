using ArchLucid.Contracts.Findings;

namespace ArchLucid.Application.InfraEvidence.Temporal;

/// <summary>A monotonic hold for temporal evidence on a not-yet-sealed, otherwise conclusive finding.</summary>
internal static class TemporalConclusionGate
{
    internal const string HoldProperty = "Evidence.TemporalConclusionHold.v1";

    internal static void MarkConclusiveFinding(Finding finding, TemporalEvidence.Assessment evidence)
    {
        ArgumentNullException.ThrowIfNull(finding);
        ArgumentNullException.ThrowIfNull(evidence);
        // Never remove an existing hold or grant readiness. New evidence must be collected and the
        // finding rebuilt on the normal scoped path. Existing advice-only findings need no stamp.
        if (evidence.Status != TemporalEvidence.Outcome.Coherent)
            finding.Properties[HoldProperty] = evidence.Status == TemporalEvidence.Outcome.Incompatible
                ? "incompatible"
                : "unknown";
    }

    internal static string? BlockingReason(Finding finding)
    {
        if (!finding.Properties.TryGetValue(HoldProperty, out string? hold))
            return null;

        // Unknown versions or malformed values do not clear a hold.
        return hold == "incompatible"
            ? $"Finding '{finding.FindingId}' has incompatible evidence times and cannot support a conclusive decision."
            : $"Finding '{finding.FindingId}' has unresolved evidence timing and cannot support a conclusive decision.";
    }
}
