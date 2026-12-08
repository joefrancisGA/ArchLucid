using ArchLucid.Application.Budgeting;
using ArchLucid.Application.Reviews;
using ArchLucid.Core.Scoping;

using Xunit;

namespace ArchLucid.Application.Tests.Reviews;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ReviewBoundedWorkTests
{
    private static ReviewWorkBudget Budget() => new(0, new(10, 100), new(2, 20),
        new Dictionary<Guid, ReviewWorkReservation>());

    [Fact]
    public void RoutineWorkCannotConsumeEitherCriticalReserve()
    {
        var budget = Budget();
        Assert.Null(budget.TryReserve(0, Guid.NewGuid(), new(9, 1), critical: false));
        Assert.Null(budget.TryReserve(0, Guid.NewGuid(), new(1, 81), critical: false));
        Assert.Empty(budget.Active);
        var routine = Assert.IsType<ReviewWorkBudget>(budget.TryReserve(0, Guid.NewGuid(), new(8, 80), false));
        Assert.Equal(new ReviewWorkUnits(2, 20), routine.Remaining);
        var critical = Assert.IsType<ReviewWorkBudget>(routine.TryReserve(1, Guid.NewGuid(), new(2, 20), true));
        Assert.Equal(default, critical.Remaining);
    }

    [Fact]
    public void CancellationReleasesOnlyUnspentCapacityAndCannotSettleTwice()
    {
        var budget = Budget();
        var id = Guid.NewGuid();
        var held = Assert.IsType<ReviewWorkBudget>(budget.TryReserve(0, id, new(4, 60), false));
        Assert.Null(held.TryReserve(0, Guid.NewGuid(), new(1, 1), false));
        ReviewWorkReservation lease = held.Active[id];
        Assert.Null(held.TrySettle(1, lease, new(5, 0)));
        var settled = Assert.IsType<ReviewWorkBudget>(held.TrySettle(1, lease, new(1, 7)));
        Assert.Equal(new ReviewWorkUnits(9, 93), settled.Remaining);
        Assert.Null(settled.TrySettle(2, lease, default));
        var reused = Assert.IsType<ReviewWorkBudget>(settled.TryReserve(2, id, new(7, 73), false));
        Assert.Null(reused.TrySettle(3, lease, default));
    }

    [Fact]
    public async Task AdmissionWaitsForCommittedHoldAndCancellationReturnsUnstartedWork()
    {
        var scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        using var cancellation = new CancellationTokenSource();
        var store = new RecordingStore(scope, Budget()) { AfterCommit = cancellation.Cancel };
        var admission = new ReviewWorkAdmission(store);
        var reservationId = Guid.NewGuid();
        await Assert.ThrowsAsync<OperationCanceledException>(() => admission.TryAdmitAsync(
            scope, reservationId, new(3, 70), false, cancellation.Token));
        Assert.Equal(2, store.Writes);
        Assert.Equal(new ReviewWorkUnits(10, 100), store.State.Remaining);
        Assert.Empty(store.State.Active);

        store.AfterCommit = null;
        store.RejectNextWrite = true;
        var accepted = await admission.TryAdmitAsync(scope, reservationId, new(8, 80), false, CancellationToken.None);
        Assert.NotNull(accepted);
        Assert.Equal(accepted, store.State.Active[reservationId]);
        Assert.Null(await admission.TryAdmitAsync(scope, Guid.NewGuid(), new(1, 1), false, CancellationToken.None));
        Assert.True(await admission.TrySettleAsync(scope, accepted, new(1, 8)));
        Assert.Equal(new ReviewWorkUnits(9, 92), store.State.Remaining);
    }

    [Fact]
    public async Task Critical_floor_releases_once_after_the_entire_pinned_plan_is_verified()
    {
        var scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var pin = new ReviewCriticalPlanPin(scope, Guid.NewGuid(), "input-v1", "rules-v1");
        var store = new RecordingStore(scope, Budget() with { CriticalPlan = pin });
        var admission = new ReviewWorkAdmission(store);
        var ct = CancellationToken.None;
        var critical = Assert.IsType<ReviewWorkReservation>(
            await admission.TryAdmitAsync(scope, Guid.NewGuid(), new(2, 20), true, ct));
        var measured = new ReviewWorkUnits(1, 5);
        ReviewWorkReceipt Receipt(ReviewCriticalPlanPin? bound, ReviewWorkMode mode = ReviewWorkMode.Exact,
            ReviewWorkStop stop = ReviewWorkStop.Completed, bool verified = true) =>
            new(bound?.InputRevision ?? pin.InputRevision, bound?.RulesRevision ?? pin.RulesRevision, mode,
                critical.Held, measured, stop, verified, bound);
        var completed = Receipt(pin);

        Assert.False(await admission.TryReleaseCriticalFloorAsync(scope, completed, ct));
        Assert.True(await admission.TrySettleAsync(scope, critical, measured));
        Assert.Equal(new ReviewWorkUnits(9, 95), store.State.Remaining);

        foreach (var invalid in new[] {
            Receipt(null),
            Receipt(pin with { PlanId = Guid.NewGuid() }),
            Receipt(pin with { Scope = ProjectScopeKey.Create(scope.TenantId, scope.WorkspaceId, Guid.NewGuid()) }),
            Receipt(pin, mode: ReviewWorkMode.Approximate),
            Receipt(pin, stop: ReviewWorkStop.Cancelled),
            Receipt(pin, verified: false),
            Receipt(pin with { InputRevision = "input-v2" }),
        })
        {
            Assert.NotEqual(completed.Fingerprint(), invalid.Fingerprint());
            Assert.False(await admission.TryReleaseCriticalFloorAsync(scope, invalid, ct));
        }

        Assert.Null(await admission.TryAdmitAsync(scope, Guid.NewGuid(), new(9, 1), false, ct));
        Assert.Null(await admission.TryAdmitAsync(scope, Guid.NewGuid(), new(1, 95), false, ct));

        store.RejectNextWrite = true;
        Assert.True(await admission.TryReleaseCriticalFloorAsync(scope, completed, ct));
        Assert.False(await admission.TryReleaseCriticalFloorAsync(scope, completed, ct));
        Assert.Equal(new ReviewWorkUnits(9, 95), store.State.Remaining);
        Assert.Null(await admission.TryAdmitAsync(scope, Guid.NewGuid(), new(10, 95), false, ct));
        Assert.Null(await admission.TryAdmitAsync(scope, Guid.NewGuid(), new(9, 96), false, ct));
        Assert.NotNull(await admission.TryAdmitAsync(scope, Guid.NewGuid(), new(9, 95), false, ct));
    }

    [Theory]
    [InlineData(true, 13)]
    [InlineData(false, 0)]
    public async Task Protected_capacity_world_matches_oracle_in_admission_units(bool confirmed, int expectedPoints)
    {
        // API/tick projection of reserved-capacity from tests/assurance/fnd162/investigation-worlds.json.
        var scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var pin = new ReviewCriticalPlanPin(scope, Guid.NewGuid(), "reserved-capacity", "oracle-world-v1");
        var store = new RecordingStore(scope, new(0, new(3, 6), new(2, 3),
            new Dictionary<Guid, ReviewWorkReservation>(), pin));
        var admission = new ReviewWorkAdmission(store);
        var ct = CancellationToken.None;
        ReviewEvidenceRead critical = new("critical-proof", scope.ProjectId, 10, 1, new(2, 3), "critical", Required: true);
        ReviewEvidenceRead routine = new("general-proof", scope.ProjectId, 3, 1, new(1, 2), "routine");
        Assert.Equal(new[] { critical, routine }, ReviewEvidenceWorkPlanner.Rank(scope.ProjectId, [routine, critical], store.State.Remaining));
        var criticalLease = Assert.IsType<ReviewWorkReservation>(
            await admission.TryAdmitAsync(scope, Guid.NewGuid(), critical.Cost, true, ct));
        Assert.True(await admission.TrySettleAsync(scope, criticalLease, critical.Cost));
        Assert.Null(await admission.TryAdmitAsync(scope, Guid.NewGuid(), routine.Cost, false, ct));
        var receipt = new ReviewWorkReceipt(pin.InputRevision, pin.RulesRevision, ReviewWorkMode.Exact,
            critical.Cost, critical.Cost, confirmed ? ReviewWorkStop.Completed : ReviewWorkStop.EvidenceUnavailable,
            confirmed, pin);
        Assert.Equal(confirmed, await admission.TryReleaseCriticalFloorAsync(scope, receipt, ct));

        int points = confirmed ? 10 : 0;

        if (await admission.TryAdmitAsync(scope, Guid.NewGuid(), routine.Cost, false, ct) is { } routineLease)
        {
            Assert.True(await admission.TrySettleAsync(scope, routineLease, routine.Cost));
            points += 3;
        }
        Assert.Equal(expectedPoints, points);
        Assert.Equal(confirmed ? new ReviewWorkUnits(0, 1) : new ReviewWorkUnits(1, 3), store.State.Remaining);
    }

    private sealed class RecordingStore(ProjectScopeKey expectedScope, ReviewWorkBudget initial) : IReviewWorkBudgetStore
    {
        internal ReviewWorkBudget State { get; private set; } = initial;
        internal Action? AfterCommit { get; set; }
        internal int Writes { get; private set; }
        internal bool RejectNextWrite { get; set; }

        public Task<ReviewWorkBudget?> ReadAsync(ProjectScopeKey project, CancellationToken cancellationToken)
        {
            Assert.Equal(expectedScope, project);
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<ReviewWorkBudget?>(State);
        }

        public Task<bool> TryWriteAsync(ProjectScopeKey project, long expectedRevision, ReviewWorkBudget replacement)
        {
            Assert.Equal(expectedScope, project);
            Assert.Equal(expectedRevision, State.Revision);

            if (RejectNextWrite)
            {
                RejectNextWrite = false;
                return Task.FromResult(false);
            }

            State = replacement;
            Writes++;
            AfterCommit?.Invoke();
            return Task.FromResult(true);
        }
    }

    [Fact]
    public void PlannerRanksDecisionUncertaintyAndCostAndExcludesConflicts()
    {
        var project = Guid.NewGuid();
        var first = new ReviewEvidenceRead("cheaper", project, 2, 8, new(1, 3));
        var expensive = first with { EvidenceId = "costlier", Cost = new(1, 4) };
        var lesser = first with { EvidenceId = "lesser", DecisionRelevance = 1, UncertaintyResolved = 20 };
        var ambiguous = first with { EvidenceId = "ambiguous" };
        Assert.Equal(new[] { first, expensive, lesser }, ReviewEvidenceWorkPlanner.Rank(project,
            new[] { expensive, first, lesser, first, ambiguous, ambiguous with { UncertaintyResolved = 99 },
                first with { ProjectId = Guid.NewGuid() },
                first with { EvidenceId = "unsupported", UncertaintyResolved = 0 },
                first with { EvidenceId = "over", Cost = new(1, 99) } }, new(3, 10)));
    }

    [Fact]
    public async Task VerifiedCheapReadRemovesRedundantWorkButPreservesRequiredCapacity()
    {
        var scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var store = new RecordingStore(scope, Budget());
        var admission = new ReviewWorkAdmission(store);
        var cheap = new ReviewEvidenceRead("existing-receipt", scope.ProjectId, 5, 5, new(1, 4), "inventory-fresh");
        var redundant = new ReviewEvidenceRead("repeat-inventory-read", scope.ProjectId, 5, 5, new(4, 50), "inventory-fresh");
        var unrelated = new ReviewEvidenceRead("other-observation", scope.ProjectId, 3, 2, new(1, 1));
        var requiredRead = new ReviewEvidenceRead("independent-cross-check", scope.ProjectId, 4, 2, new(2, 20),
            "inventory-fresh", Required: true);
        var candidates = new[] { redundant, unrelated, cheap, requiredRead };
        Assert.Equal(new[] { cheap, redundant, requiredRead, unrelated },
            ReviewEvidenceWorkPlanner.Rank(scope.ProjectId, candidates, store.State.Remaining));

        var first = await admission.TryAdmitAsync(scope, Guid.NewGuid(), cheap.Cost, false, CancellationToken.None);
        Assert.NotNull(first);
        Assert.True(await admission.TrySettleAsync(scope, first, cheap.Cost));

        // The synthetic receipt resolves only the shared question. An independently required
        // cross-check remains eligible, and admission still owns the budget.
        Assert.Equal(new[] { requiredRead, unrelated }, ReviewEvidenceWorkPlanner.RankAfterVerifiedRead(
            scope.ProjectId, candidates, store.State.Remaining, cheap.EvidenceId));
        Assert.Contains(redundant, ReviewEvidenceWorkPlanner.RankAfterVerifiedRead(
            scope.ProjectId, [.. candidates, cheap with { DecisionQuestion = "conflicting-description" }],
            store.State.Remaining, cheap.EvidenceId));
        Assert.Contains(redundant, ReviewEvidenceWorkPlanner.RankAfterVerifiedRead(
            scope.ProjectId, candidates, store.State.Remaining, "read-not-in-this-project"));
        Assert.Null(await admission.TryAdmitAsync(scope, Guid.NewGuid(), new(8, 77), false, CancellationToken.None));
        var required = await admission.TryAdmitAsync(scope, Guid.NewGuid(), requiredRead.Cost, true, CancellationToken.None);
        Assert.NotNull(required);
        Assert.True(await admission.TrySettleAsync(scope, required, new(2, 20)));
        Assert.Equal(new ReviewWorkUnits(7, 76), store.State.Remaining);
    }

    [Theory]
    [InlineData(0, 0, true, true)]
    [InlineData(1, 0, true, false)]
    [InlineData(0, 1, true, false)]
    [InlineData(0, 2, false, false)]
    [InlineData(0, 3, true, false)]
    [InlineData(0, 0, false, false)]
    public void ReceiptCannotTurnIncompleteOrApproximateWorkIntoFinality(
        int mode, int stop, bool verified, bool final)
    {
        ReviewWorkReceipt Make(string revision, int consumed) => new(revision, "rules-A",
            (ReviewWorkMode)mode, new(4, 20), new(consumed, 1), (ReviewWorkStop)stop, verified);

        var receipt = Make("input-A", 1);
        Assert.Equal(final, receipt.CanSupportFinalVerdict);
        Assert.Equal(receipt.Fingerprint(), Make("input-A", 1).Fingerprint());
        Assert.NotEqual(receipt.Fingerprint(), Make("input-B", 1).Fingerprint());
        Assert.NotEqual(receipt.Fingerprint(), Make("input-A", 2).Fingerprint());
    }
}
