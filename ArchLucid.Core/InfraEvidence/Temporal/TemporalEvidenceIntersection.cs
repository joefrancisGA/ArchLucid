using ArchLucid.Core.Scoping;

namespace ArchLucid.Core.InfraEvidence.Temporal;

/// <summary>Intersection of proven half-open validity intervals within one project snapshot scope.</summary>
public static class TemporalEvidenceIntersection
{
    public static TemporalIntersectionAssessment Assess(
        ProjectSnapshotScopeKey scope,
        IReadOnlyList<TemporalRequirement> required,
        IReadOnlyList<TemporalObservation> observations)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(required);
        ArgumentNullException.ThrowIfNull(observations);

        if (required.Count is 0 or > TemporalEvidenceLimits.MaximumRequirements || observations.Count > TemporalEvidenceLimits.MaximumRequirements
            || required.Any(r => r is null || r.ResourceId == Guid.Empty || !Token(r.AssertionKey))
            || required.Distinct().Count() != required.Count)
            return new(TemporalIntersectionOutcome.Unknown, null, null, [], "invalid-requirements");

        var requiredSet = required.ToHashSet();
        if (observations.Any(o => o is null || o.Scope != scope || !requiredSet.Contains(o.Subject)))
            return new(TemporalIntersectionOutcome.Unknown, null, null, required.ToArray(), "unbound-observation");

        var grouped = observations.ToLookup(o => o.Subject);
        List<TemporalRequirement> unresolved = [];
        DateTimeOffset start = DateTimeOffset.MinValue;
        DateTimeOffset end = DateTimeOffset.MaxValue;
        foreach (var subject in required)
        {
            var candidates = grouped[subject].Take(2).ToArray();
            if (candidates.Length != 1 || !TryWindow(candidates[0], out var from, out var until))
            {
                unresolved.Add(subject);
                continue;
            }

            if (from > start)
                start = from;
            if (until < end)
                end = until;
        }

        if (unresolved.Count > 0)
            return new(TemporalIntersectionOutcome.Unknown, null, null, unresolved.AsReadOnly(), "missing-ambiguous-or-unproven-validity");
        if (start >= end)
            return new(TemporalIntersectionOutcome.Incompatible, null, null, required.ToArray(), "no-common-effective-interval");

        return new(TemporalIntersectionOutcome.Coherent, start, end, [], "supported-common-effective-interval");
    }

    internal static bool TryWindow(TemporalObservation row, out DateTimeOffset start, out DateTimeOffset end)
    {
        start = end = default;
        if (!row.ContinuityVerified || !Token(row.EvidenceId, TemporalEvidenceLimits.MaximumEvidenceReferenceLength) || !Token(row.ResourceVersion)
            || row.ClockUncertainty < TimeSpan.Zero || row.ClockUncertainty > TemporalEvidenceLimits.MaximumClockUncertainty
            || row.EffectiveFromUtc is not DateTimeOffset from || row.EffectiveUntilUtc is not DateTimeOffset until
            || from.Offset != TimeSpan.Zero || until.Offset != TimeSpan.Zero
            || row.CollectionStartedUtc.Offset != TimeSpan.Zero || row.CollectionEndedUtc.Offset != TimeSpan.Zero
            || row.ObservedUtc.Offset != TimeSpan.Zero || row.IngestedUtc.Offset != TimeSpan.Zero
            || row.CollectionStartedUtc > row.ObservedUtc || row.ObservedUtc > row.CollectionEndedUtc
            || row.CollectionEndedUtc > row.IngestedUtc || from > row.ObservedUtc || row.ObservedUtc >= until
            || until - from <= row.ClockUncertainty + row.ClockUncertainty)
            return false;

        // Shrink both ends rather than treating collection order, ingestion, or clock skew as continuity.
        start = from + row.ClockUncertainty;
        end = until - row.ClockUncertainty;
        return start < end;
    }

    internal static bool Token(string? value, int maxLength = 256) => value is { Length: > 0 }
        && value.Length <= maxLength && !string.IsNullOrWhiteSpace(value) && value == value.Trim() && !value.Any(char.IsControl);
}