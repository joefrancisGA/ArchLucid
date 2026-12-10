using System.Text.Json;

using ArchLucid.Application.Budgeting;
using ArchLucid.Application.Reviews;
using ArchLucid.Core.Scoping;

internal static class ReviewWorkReplay
{
    private sealed record Candidate(string Id, int Weight, int Calls, long Time, string Question, bool Critical);
    private sealed record Request(int Calls, long Time, int ReserveCalls, long ReserveTime, Candidate[] Candidates);
    private sealed record Reply(int Calls, long Time, bool Verified);

    internal static async Task RunAsync()
    {
        var scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var request = JsonSerializer.Deserialize<Request>(Console.ReadLine()!)!;
        ReviewCriticalPlanPin? criticalPlan = request.ReserveCalls > 0 || request.ReserveTime > 0
            ? new(scope, Guid.NewGuid(), "oracle-world-v1", "review-work-replay-v1")
            : null;
        var store = new FixtureStore(scope, new(0, new(request.Calls, request.Time),
            new(request.ReserveCalls, request.ReserveTime), new Dictionary<Guid, ReviewWorkReservation>(), criticalPlan));
        var admission = new ReviewWorkAdmission(store);
        var reads = request.Candidates.Select(row => new ReviewEvidenceRead(row.Id, scope.ProjectId,
            row.Weight, 1, new(row.Calls, row.Time), row.Question, row.Critical)).ToArray();
        var remaining = ReviewEvidenceWorkPlanner.Rank(scope.ProjectId, reads, store.Budget.Remaining);
        var done = new HashSet<string>(StringComparer.Ordinal);
        while (remaining.Count > 0)
        {
            ReviewEvidenceRead? selected = null;
            ReviewWorkReservation? lease = null;
            foreach (var read in remaining)
            {
                lease = await admission.TryAdmitAsync(scope, Guid.NewGuid(), read.Cost, read.Required, CancellationToken.None);
                if (lease is not null)
                {
                    selected = read;
                    break;
                }
            }
            if (selected is null || lease is null)
                break;
            var afterHold = store.Budget.Remaining;
            Console.WriteLine(JsonSerializer.Serialize(new { selected = selected.EvidenceId, afterHold.AzureCalls, afterHold.WorkerMilliseconds }));
            var reply = JsonSerializer.Deserialize<Reply>(Console.ReadLine()!)!;
            ReviewWorkUnits measured = new(reply.Calls, reply.Time);
            if (!await admission.TrySettleAsync(scope, lease, measured))
                throw new InvalidOperationException("Fixture settlement did not commit.");

            if (reply.Verified && selected.Required && store.Budget.CriticalPlan is { } pin)
            {
                ReviewWorkReceipt completion = new(
                    pin.InputRevision,
                    pin.RulesRevision,
                    ReviewWorkMode.Exact,
                    selected.Cost,
                    measured,
                    ReviewWorkStop.Completed,
                    allRequiredEvidenceVerified: true,
                    pin);
                await admission.TryReleaseCriticalFloorAsync(scope, completion, CancellationToken.None);
            }

            done.Add(selected.EvidenceId);
            remaining = (reply.Verified
                    ? ReviewEvidenceWorkPlanner.RankAfterVerifiedRead(scope.ProjectId,
                        [.. remaining.Where(row => !done.Contains(row.EvidenceId)), selected],
                        store.Budget.Remaining, selected.EvidenceId)
                    : ReviewEvidenceWorkPlanner.Rank(scope.ProjectId, remaining, store.Budget.Remaining))
                .Where(row => !done.Contains(row.EvidenceId)).ToArray();
        }

        Console.WriteLine(JsonSerializer.Serialize(new
        {
            completed = true,
            store.Budget.Remaining.AzureCalls,
            store.Budget.Remaining.WorkerMilliseconds,
            active = store.Budget.Active.Count,
        }));
    }

    private sealed class FixtureStore(ProjectScopeKey scope, ReviewWorkBudget current) : IReviewWorkBudgetStore
    {
        internal ReviewWorkBudget Budget { get; private set; } = current;

        public Task<ReviewWorkBudget?> ReadAsync(ProjectScopeKey project, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<ReviewWorkBudget?>(project == scope ? Budget : null);
        }

        public Task<bool> TryWriteAsync(ProjectScopeKey project, long revision, ReviewWorkBudget replacement)
        {
            if (project != scope || revision != Budget.Revision)
                return Task.FromResult(false);
            Budget = replacement;
            return Task.FromResult(true);
        }
    }
}
