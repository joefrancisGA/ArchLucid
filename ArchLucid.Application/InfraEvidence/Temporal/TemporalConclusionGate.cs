using ArchLucid.Contracts.Findings;

namespace ArchLucid.Application.InfraEvidence.Temporal;

/// <summary>A monotonic hold for temporal evidence on a not-yet-sealed, otherwise conclusive finding.</summary>
internal static class TemporalConclusionGate
{
    internal const string HoldProperty = FindingTemporalConclusionHold.PropertyKey;

    internal static void MarkConclusiveFinding(Finding finding, TemporalEvidence.Assessment evidence)
    {
        ArgumentNullException.ThrowIfNull(finding);
        ArgumentNullException.ThrowIfNull(evidence);

        // Never remove an existing hold or grant readiness. New evidence must be collected and the
        // finding rebuilt on the normal scoped path. Existing advice-only findings need no stamp.
        if (evidence.Status == TemporalEvidence.Outcome.Coherent)
            return;

        string newHold = evidence.Status == TemporalEvidence.Outcome.Incompatible
            ? FindingTemporalConclusionHold.Incompatible
            : FindingTemporalConclusionHold.Unknown;

        // Monotonic hold semantics:
        // - Don't overwrite/downgrade an existing hold.
        // - Allow an upgrade from FindingTemporalConclusionHold.Unknown -> FindingTemporalConclusionHold.Incompatible.
        // - Malformed/unknown values are treated as holds and must not be replaced here.
        if (!finding.Properties.TryGetValue(HoldProperty, out string? existingHold) || existingHold is null)
        {
            finding.Properties[HoldProperty] = newHold;
            return;
        }

        if (existingHold == FindingTemporalConclusionHold.Incompatible)
            return;

        if (existingHold == FindingTemporalConclusionHold.Unknown && newHold == FindingTemporalConclusionHold.Incompatible)
            finding.Properties[HoldProperty] = FindingTemporalConclusionHold.Incompatible;
    }

    internal static string? BlockingReason(Finding finding)
    {
        string? hold = FindingTemporalConclusionHold.Read(finding);
        if (hold is null)
            return null;

        // Unknown versions or malformed values do not clear a hold.
        return hold == FindingTemporalConclusionHold.Incompatible
            ? $"Finding '{finding.FindingId}' has incompatible evidence times and cannot support a conclusive decision."
            : $"Finding '{finding.FindingId}' has unresolved evidence timing and cannot support a conclusive decision.";
    }
}
