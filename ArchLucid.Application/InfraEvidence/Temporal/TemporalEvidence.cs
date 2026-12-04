using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.InfraEvidence.Temporal;

/// <summary>Timing facts attached to an already authorized evidence assertion, not a new source of authority.</summary>
internal static class TemporalEvidence
{
    internal const int MaximumRequirements = 64;
    // Match dbo.SecurityEvidencePathHops.EvidenceReference without widening assertion keys or versions.
    private const int MaximumEvidenceReferenceLength = 512;

    internal enum Outcome { Unknown, Incompatible, Coherent }

    internal sealed record Requirement(Guid ResourceId, string AssertionKey);

    internal sealed record Observation(ProjectSnapshotScopeKey Scope, Requirement Subject, string EvidenceId,
        DateTimeOffset CollectionStartedUtc, DateTimeOffset CollectionEndedUtc, DateTimeOffset ObservedUtc,
        DateTimeOffset IngestedUtc, DateTimeOffset? EffectiveFromUtc, DateTimeOffset? EffectiveUntilUtc,
        TimeSpan ClockUncertainty, string? ResourceVersion, bool ContinuityVerified);

    internal sealed record Assessment(Outcome Status, DateTimeOffset? CommonFromUtc, DateTimeOffset? CommonUntilUtc,
        IReadOnlyList<Requirement> Unresolved, string Reason);

    internal static Assessment Assess(ProjectSnapshotScopeKey scope, IReadOnlyList<Requirement> required,
        IReadOnlyList<Observation> observations)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(required);
        ArgumentNullException.ThrowIfNull(observations);

        if (required.Count is 0 or > MaximumRequirements || observations.Count > MaximumRequirements
            || required.Any(r => r is null || r.ResourceId == Guid.Empty || !Token(r.AssertionKey))
            || required.Distinct().Count() != required.Count)
            return new(Outcome.Unknown, null, null, [], "invalid-requirements");

        var requiredSet = required.ToHashSet();
        if (observations.Any(o => o is null || o.Scope != scope || !requiredSet.Contains(o.Subject)))
            return new(Outcome.Unknown, null, null, required.ToArray(), "unbound-observation");

        var grouped = observations.ToLookup(o => o.Subject);
        List<Requirement> unresolved = [];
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
            return new(Outcome.Unknown, null, null, unresolved.AsReadOnly(), "missing-ambiguous-or-unproven-validity");
        if (start >= end)
            return new(Outcome.Incompatible, null, null, required.ToArray(), "no-common-effective-interval");

        return new(Outcome.Coherent, start, end, [], "supported-common-effective-interval");
    }

    private static bool TryWindow(Observation row, out DateTimeOffset start, out DateTimeOffset end)
    {
        start = end = default;
        if (!row.ContinuityVerified || !Token(row.EvidenceId, MaximumEvidenceReferenceLength) || !Token(row.ResourceVersion)
            || row.ClockUncertainty < TimeSpan.Zero || row.ClockUncertainty > TimeSpan.FromDays(1)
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

    private static bool Token(string? value, int maxLength = 256) => value is { Length: > 0 }
        && value.Length <= maxLength && !string.IsNullOrWhiteSpace(value) && value == value.Trim() && !value.Any(char.IsControl);
}
