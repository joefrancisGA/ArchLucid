using ArchLucid.Core.Scoping;

using static ArchLucid.Application.InfraEvidence.Temporal.TemporalEvidence;

namespace ArchLucid.Application.InfraEvidence.Temporal;

/// <summary>Read-only plan. Every attempt spends the caller's existing budget, including incomplete observations.</summary>
internal static class TemporalRecollectionPlanner
{
    internal sealed record Plan(ProjectSnapshotScopeKey Scope, IReadOnlyList<Requirement> Next,
        IReadOnlyList<Requirement> Deferred, string Reason)
    {
        internal bool ResolvesEvidence => false;
    }

    internal static Plan Build(ProjectSnapshotScopeKey scope, IReadOnlyList<Requirement> required,
        IReadOnlyList<Observation> observations, int attemptLimit, int attemptsUsed, DateTimeOffset nowUtc,
        DateTimeOffset deadlineUtc)
    {
        if (attemptLimit is < 0 or > MaximumRequirements || attemptsUsed < 0 || attemptsUsed > attemptLimit
            || nowUtc.Offset != TimeSpan.Zero || deadlineUtc.Offset != TimeSpan.Zero)
            throw new ArgumentException("The recollection limits must be bounded and expressed in UTC.");

        var assessment = Assess(scope, required, observations);
        if (assessment.Status == Outcome.Coherent)
            return new(scope, [], [], "supported-common-effective-interval");

        if (assessment.Reason is "invalid-requirements" or "unbound-observation")
            return new(scope, [], assessment.Unresolved, assessment.Reason);

        int remaining = nowUtc >= deadlineUtc ? 0 : attemptLimit - attemptsUsed;
        var ordered = assessment.Unresolved.OrderBy(r => r.ResourceId)
            .ThenBy(r => r.AssertionKey, StringComparer.Ordinal).ToArray();
        return new(scope, ordered.Take(remaining).ToArray(), ordered.Skip(remaining).ToArray(),
            remaining == 0 ? $"recollection-budget-exhausted:{assessment.Reason}" : assessment.Reason);
    }
}
