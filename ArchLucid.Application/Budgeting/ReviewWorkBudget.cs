namespace ArchLucid.Application.Budgeting;

/// <summary>Azure calls and worker milliseconds are separate, non-interchangeable units.</summary>
internal readonly record struct ReviewWorkUnits(int AzureCalls, long WorkerMilliseconds)
{
    internal bool IsValid => AzureCalls >= 0 && WorkerMilliseconds >= 0;

    internal bool Fits(ReviewWorkUnits limit) =>
        AzureCalls <= limit.AzureCalls && WorkerMilliseconds <= limit.WorkerMilliseconds;

    internal ReviewWorkUnits Minus(ReviewWorkUnits used) =>
        new(AzureCalls - used.AzureCalls, WorkerMilliseconds - used.WorkerMilliseconds);
}

internal sealed record ReviewWorkReservation(Guid Id, long AdmittedRevision, ReviewWorkUnits Held);
internal sealed record ReviewWorkBudget(
    long Revision,
    ReviewWorkUnits Remaining,
    ReviewWorkUnits CriticalFloor,
    IReadOnlyDictionary<Guid, ReviewWorkReservation> Active)
{
    // The caller must commit the returned state with a durable, revision-checked write
    // before admitting work. This transition does not provide a storage or worker lease.
    internal ReviewWorkBudget? TryReserve(long expectedRevision, Guid id, ReviewWorkUnits units, bool critical)
    {
        if (Revision != expectedRevision || id == Guid.Empty || Active.ContainsKey(id)
            || !units.IsValid || units == default || !units.Fits(Remaining))
        {
            return null;
        }

        var after = Remaining.Minus(units);
        if (!critical
            && (units.AzureCalls > 0 && after.AzureCalls < CriticalFloor.AzureCalls
                || units.WorkerMilliseconds > 0 && after.WorkerMilliseconds < CriticalFloor.WorkerMilliseconds))
        {
            return null;
        }

        long nextRevision = checked(Revision + 1);
        return this with
        {
            Revision = nextRevision,
            Remaining = after,
            Active = new Dictionary<Guid, ReviewWorkReservation>(Active) { [id] = new(id, nextRevision, units) },
        };
    }

    // Completion and cancellation settle the same measured consumption exactly once.
    internal ReviewWorkBudget? TrySettle(long expectedRevision, ReviewWorkReservation lease, ReviewWorkUnits consumed)
    {
        if (Revision != expectedRevision || !Active.TryGetValue(lease.Id, out var hold)
            || hold != lease || !consumed.IsValid || !consumed.Fits(hold.Held))
        {
            return null;
        }

        var active = new Dictionary<Guid, ReviewWorkReservation>(Active);
        active.Remove(lease.Id);
        var unused = hold.Held.Minus(consumed);
        return this with
        {
            Revision = checked(Revision + 1),
            Remaining = new(
                checked(Remaining.AzureCalls + unused.AzureCalls),
                checked(Remaining.WorkerMilliseconds + unused.WorkerMilliseconds)),
            Active = active,
        };
    }
}
