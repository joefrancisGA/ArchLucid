using ArchLucid.Application.Reviews;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Budgeting;

/// <summary>
/// Storage contract for all-or-none budget updates. Implementations must scope both operations
/// to the specified project and atomically check the expected revision before committing.
/// </summary>
internal interface IReviewWorkBudgetStore
{
    Task<ReviewWorkBudget?> ReadAsync(ProjectScopeKey project, CancellationToken cancellationToken);
    Task<bool> TryWriteAsync(ProjectScopeKey project, long expectedRevision, ReviewWorkBudget replacement);
}

/// <summary>
/// An admission boundary for callers that can provide an atomic budget store. No worker or
/// Azure calls may start until the reservation is returned. Keep an unsettled hold on an
/// ambiguous completion rather than reissuing capacity that may already have been used.
/// </summary>
internal sealed class ReviewWorkAdmission(IReviewWorkBudgetStore store)
{
    private const int MaximumAttempts = 5;

    internal async Task<ReviewWorkReservation?> TryAdmitAsync(
        ProjectScopeKey project, Guid reservationId, ReviewWorkUnits work, bool critical,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(project);
        for (int attempt = 0; attempt < MaximumAttempts; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var current = await store.ReadAsync(project, cancellationToken);
            var reserved = current?.TryReserve(current.Revision, reservationId, work, critical);
            if (current is null || reserved is null)
            {
                return null;
            }

            cancellationToken.ThrowIfCancellationRequested();
            // Once issued, the atomic write is not cancelled mid-commit.
            if (await store.TryWriteAsync(project, current.Revision, reserved))
            {
                ReviewWorkReservation lease = reserved.Active[reservationId];
                if (cancellationToken.IsCancellationRequested)
                {
                    // No work has been handed to the caller. Release the entire hold.
                    // On an unresolved write conflict, keep the hold for reconciliation.
                    await TrySettleAsync(project, lease, default);
                    cancellationToken.ThrowIfCancellationRequested();
                }

                return lease;
            }
        }

        return null;
    }

    // The scoped coordinator supplies the durable receipt for the entire pinned critical plan.
    // A conflicting write is re-read, so concurrent holds cannot be bypassed by a stale result.
    internal async Task<bool> TryReleaseCriticalFloorAsync(
        ProjectScopeKey project, ReviewWorkReceipt completion, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(completion);
        for (int attempt = 0; attempt < MaximumAttempts; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var current = await store.ReadAsync(project, cancellationToken);
            var completed = current?.TryCompleteCriticalPlan(project, completion);
            if (current is null || completed is null)
            {
                return false;
            }

            cancellationToken.ThrowIfCancellationRequested();
            if (await store.TryWriteAsync(project, current.Revision, completed))
            {
                return true;
            }
        }

        return false;
    }

    internal async Task<bool> TrySettleAsync(
        ProjectScopeKey project, ReviewWorkReservation lease, ReviewWorkUnits measured)
    {
        ArgumentNullException.ThrowIfNull(project);
        for (int attempt = 0; attempt < MaximumAttempts; attempt++)
        {
            // Settlement must remain possible after the job token is cancelled.
            var current = await store.ReadAsync(project, CancellationToken.None);
            var settled = current?.TrySettle(current.Revision, lease, measured);
            if (current is null || settled is null)
            {
                return false;
            }

            if (await store.TryWriteAsync(project, current.Revision, settled))
            {
                return true;
            }
        }

        return false;
    }
}
