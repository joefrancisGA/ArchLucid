using ArchLucid.Application.Budgeting;
using ArchLucid.Core.Budgeting;

if (args is ["--review-work"])
{
    await ReviewWorkReplay.RunAsync();
    return;
}

if (args is ["--product-receipt", var product] && product is "ArchLucid" or "SecureNow")
{
    await AdaptiveInvestigationReceiptRunner.RunAsync(product);
    return;
}

var current = new DateTimeOffset(2026, 1, 10, 12, 0, 0, TimeSpan.Zero);
Guid primary = Guid.Parse("11111111-0000-0000-0000-000000000001");
Guid other = Guid.Parse("11111111-0000-0000-0000-000000000002");
int passed = 0;
var store = new InMemoryRunScopedLlmBudgetReservationStore();

var left = Request(primary, "left", 5m);
var right = Request(primary, "right", 5m);
var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
Task<RunScopedLlmBudgetReservationStoreResult>[] racers = [Race(left), Race(right)];
start.SetResult();
var results = await Task.WhenAll(racers);
Check(results.Count(r => r.Allowed) == 1, "Competing reservations cannot both consume the same headroom.");
Check(results.Single(r => !r.Allowed).RejectionReason == RunScopedLlmBudgetReservationStoreRejectionReason.MonthlyCeilingExceeded,
    "The losing reservation is rejected at the authorized ceiling.");

var first = results[0].Allowed ? left : right;
var duplicate = await store.TryReserveAsync(Request(primary, first.RunId, 5m));
Check(duplicate.Allowed && duplicate.ReservationId == first.ReservationId, "Retry reuses the original pending reservation.");
Check((await store.TryReserveAsync(Request(primary, "other-slot", 3m))).Allowed,
    "A retry does not consume capacity a second time.");
Check((await store.TryReserveAsync(Request(other, "independent-scope", 8m))).Allowed,
    "A separate tenant reservation does not consume the first tenant's capacity.");

await store.ReleaseAsync(first.ReservationId);
Check((await store.TryReserveAsync(Request(primary, "after-release", 5m))).Allowed,
    "Releasing a reservation returns its pending capacity.");

var settlementStore = new InMemoryRunScopedLlmBudgetReservationStore();
var settlement = await settlementStore.TryReserveAsync(Request(primary, "before-settlement", 6m));
Check(settlement.Allowed, "The initial reservation fits the cap.");
await settlementStore.CommitAsync(settlement.ReservationId!.Value, 3m);
Check(!(await settlementStore.TryReserveAsync(Request(primary, "overspend", 6m, pressure: 5m))).Allowed,
    "The caller's settled pressure still prevents exceeding the hard cap.");
Check((await settlementStore.TryReserveAsync(Request(primary, "after-settlement", 5m, pressure: 5m))).Allowed,
    "Lower actual cost leaves exactly the allowed headroom.");

var cancelStore = new InMemoryRunScopedLlmBudgetReservationStore();
using (var source = new CancellationTokenSource())
{
    source.Cancel();
    try
    {
        await cancelStore.TryReserveAsync(Request(primary, "cancelled", 8m), source.Token);
        throw new InvalidOperationException("A cancelled reservation was not rejected.");
    }
    catch (OperationCanceledException)
    {
        passed++;
    }
}
Check((await cancelStore.TryReserveAsync(Request(primary, "uncancelled", 8m))).Allowed,
    "Pre-admission cancellation does not consume the budget.");
Check((await cancelStore.TryReserveAsync(Request(primary, "after-expiry", 8m, at: current.AddMinutes(2)))).Allowed,
    "An expired pending reservation is not carried into new admission.");

Console.WriteLine($"{passed} native reservation checks passed. No provider or database was called.");

Task<RunScopedLlmBudgetReservationStoreResult> Race(RunScopedLlmBudgetReservationRequest request) =>
    Task.Run(async () =>
    {
        await start.Task;
        return await store.TryReserveAsync(request);
    });

RunScopedLlmBudgetReservationRequest Request(Guid tenant, string run, decimal amount, decimal pressure = 2m,
    DateTimeOffset? at = null) => new()
{
    ReservationId = Guid.NewGuid(),
    TenantId = tenant,
    RunId = run,
    IdempotencyKey = $"assurance-{tenant:N}-{run}",
    PeriodKey = "2026-01",
    UtcNow = at ?? current,
    ReserveUsd = amount,
    CurrentPressureUsd = pressure,
    HardCapUsd = 10m,
    AccountingGracePercent = 0m,
    ReservationTtl = TimeSpan.FromMinutes(1),
};

void Check(bool value, string reason)
{
    if (!value)
        throw new InvalidOperationException(reason);
    passed++;
}
