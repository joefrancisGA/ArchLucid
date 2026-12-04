using ArchLucid.Core.Scoping;

using static ArchLucid.Application.InfraEvidence.Temporal.TemporalEvidence;

namespace ArchLucid.Application.InfraEvidence.Temporal;

/// <summary>Bounded reconciliation over an already authorized, read-only refresh seam.</summary>
internal static class TemporalRecollectionRunner
{
    internal enum ReadStatus { Observed, Unavailable, Throttled }

    // The caller must resolve these monotonic generations from an authoritative scoped source.
    // An unchanged resource version alone does not rule out an ABA change.
    internal sealed record Refresh(ReadStatus Status, Observation? Observation, string? BeforeVersion,
        string? AfterVersion, long? BeforeGeneration, long? AfterGeneration);

    internal sealed record Result(Assessment Assessment, int Attempts, string Disposition);

    internal static async Task<Result> RecollectAsync(ProjectSnapshotScopeKey scope,
        IReadOnlyList<Requirement> required, IReadOnlyList<Observation> retained,
        int attemptLimit, DateTimeOffset deadlineUtc, TimeProvider clock,
        Func<ProjectSnapshotScopeKey, Requirement, CancellationToken, Task<Refresh>> read,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(read);
        cancellationToken.ThrowIfCancellationRequested();
        DateTimeOffset started = clock.GetUtcNow();
        if (deadlineUtc - started > TimeSpan.FromMinutes(5))
            throw new ArgumentOutOfRangeException(nameof(deadlineUtc), "Recollection must fit its five-minute budget.");

        var plan = TemporalRecollectionPlanner.Build(scope, required, retained, attemptLimit, 0, started, deadlineUtc);
        if (plan.Next.Count == 0)
            return new(Assess(scope, required, retained), 0, plan.Reason);

        // Read-side candidate view only. The original observations and the sealed snapshot stay immutable.
        var scratch = retained.ToList();
        var pending = new Queue<Requirement>(plan.Next.Concat(plan.Deferred));
        int attempts = 0;
        using var budget = new CancellationTokenSource(deadlineUtc - started, clock);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, budget.Token);
        while (attempts < attemptLimit)
        {
            cancellationToken.ThrowIfCancellationRequested();
            DateTimeOffset requestTime = clock.GetUtcNow();
            if (budget.IsCancellationRequested || requestTime >= deadlineUtc)
                return Unresolved("recollection-deadline-expired");

            var requested = pending.Dequeue();
            Refresh response;
            attempts++;
            try
            {
                response = await read(scope, requested, linked.Token).WaitAsync(linked.Token);
            }
            catch (OperationCanceledException) when (budget.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
            {
                return Unresolved("recollection-deadline-expired");
            }

            cancellationToken.ThrowIfCancellationRequested();
            DateTimeOffset received = clock.GetUtcNow();
            if (budget.IsCancellationRequested || received >= deadlineUtc)
                return Unresolved("recollection-deadline-expired");
            if (response.Status == ReadStatus.Throttled)
                return Unresolved("recollection-throttled");
            if (response.Status != ReadStatus.Observed || response.Observation is not { } observation)
            {
                pending.Enqueue(requested);
                continue;
            }
            if (observation.Scope != scope || observation.Subject != requested)
                return Unresolved("recollection-returned-unbound-evidence");
            if (Assess(scope, [requested], [observation]).Status != Outcome.Coherent ||
                !IsStable(response, observation, requestTime, received) ||
                scratch.Any(row => row.Subject == requested && row.EvidenceId == observation.EvidenceId))
            {
                pending.Enqueue(requested);
                continue;
            }

            scratch.RemoveAll(row => row.Subject == requested);
            scratch.Add(observation);
            var assessment = Assess(scope, required, scratch);
            if (assessment.Status == Outcome.Coherent)
                return new(assessment, attempts, "reconciled-supported-common-interval");

            // Revisit a successfully refreshed subject only if it is still implicated. The other
            // targets keep their turns, so an unstable first read cannot starve the queue.
            var unresolved = assessment.Unresolved.ToHashSet();
            var ordered = pending.Where(unresolved.Contains).ToList();
            ordered.AddRange(assessment.Unresolved.Where(subject => !ordered.Contains(subject)));
            pending = new Queue<Requirement>(ordered);
            if (pending.Count == 0)
                return Unresolved("recollection-did-not-converge");
        }
        return Unresolved("recollection-attempts-exhausted");

        Result Unresolved(string reason)
        {
            var latest = Assess(scope, required, scratch);
            // No provisional refresh confers authority on an expired, throttled or exhausted run.
            return new(new(Outcome.Unknown, null, null, latest.Unresolved, reason), attempts, reason);
        }
    }

    private static bool IsStable(Refresh refresh, Observation observation, DateTimeOffset requested, DateTimeOffset received) =>
        refresh.BeforeGeneration is >= 0 && refresh.BeforeGeneration == refresh.AfterGeneration &&
        !string.IsNullOrWhiteSpace(refresh.BeforeVersion) &&
        string.Equals(refresh.BeforeVersion, refresh.AfterVersion, StringComparison.Ordinal) &&
        string.Equals(refresh.BeforeVersion, observation.ResourceVersion, StringComparison.Ordinal) &&
        observation.CollectionStartedUtc >= requested && observation.IngestedUtc <= received &&
        observation.EffectiveFromUtc is { } from && observation.EffectiveUntilUtc is { } until &&
        from + observation.ClockUncertainty <= observation.ObservedUtc &&
        observation.ObservedUtc < until - observation.ClockUncertainty;
}
