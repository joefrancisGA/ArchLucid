using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.InfraEvidence.RemediationInstances;

/// <summary>Interprets already authorized, scoped evidence. It never grants execution authority.</summary>
internal static class RemediationTimingReadiness
{
    internal sealed record ActionScope(ProjectScopeKey Project, Guid InstanceId, Guid TargetId, Guid PatternVersionId);
    internal sealed record ApprovedWindow(ActionScope Scope, Guid ApprovalId, DateTimeOffset Start, DateTimeOffset End);
    internal sealed record RollbackReceipt(ActionScope Scope, Guid EvidenceId, DateTimeOffset TestedAt, DateTimeOffset ExpiresAt);

    internal sealed record ScopedEvidence(ApprovedWindow? Window, RollbackReceipt? Rollback);

    /// <summary>Reads only evidence whose authority was verified by the scoped application adapter.</summary>
    internal interface IEvidenceReader
    {
        Task<ScopedEvidence?> ReadAsync(ActionScope scope, CancellationToken cancellationToken);
    }

    internal static async Task<Review> ReadReviewAsync(ActionScope scope, string recommendation, TimeProvider clock,
        IEvidenceReader evidence, CancellationToken cancellationToken)
    {
        ValidateRequest(scope, recommendation);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(evidence);
        cancellationToken.ThrowIfCancellationRequested();

        ScopedEvidence? recorded = await evidence.ReadAsync(scope, cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        // Time is sampled after I/O so an in-flight read cannot extend the receipt's life.
        return Evaluate(scope, recommendation, clock.GetUtcNow(), recorded?.Window, recorded?.Rollback);
    }

    internal enum WindowStatus { Unverified, Outside, Open }
    internal enum RollbackStatus { Unverified, Expired, Current }

    internal sealed record Review(string Recommendation, WindowStatus Window, RollbackStatus Rollback)
    {
        internal bool TimingAndRollbackReady => Window == WindowStatus.Open && Rollback == RollbackStatus.Current;
    }

    internal static Review Evaluate(ActionScope scope, string recommendation, DateTimeOffset at,
        ApprovedWindow? window, RollbackReceipt? rollback)
    {
        ValidateRequest(scope, recommendation);

        WindowStatus windowStatus = WindowStatus.Unverified;
        if (window is not null && window.Scope == scope && window.ApprovalId != Guid.Empty && window.Start < window.End)
            windowStatus = at >= window.Start && at < window.End ? WindowStatus.Open : WindowStatus.Outside;

        RollbackStatus rollbackStatus = RollbackStatus.Unverified;
        if (rollback is not null && rollback.Scope == scope && rollback.EvidenceId != Guid.Empty
            && rollback.TestedAt < rollback.ExpiresAt && rollback.TestedAt <= at)
            rollbackStatus = at < rollback.ExpiresAt ? RollbackStatus.Current : RollbackStatus.Expired;

        return new(recommendation, windowStatus, rollbackStatus);
    }

    private static void ValidateRequest(ActionScope scope, string recommendation)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentException.ThrowIfNullOrWhiteSpace(recommendation);
        if (scope.Project is null || scope.InstanceId == Guid.Empty || scope.TargetId == Guid.Empty
            || scope.PatternVersionId == Guid.Empty)
            throw new ArgumentException(
                "Remediation timing evidence requires a fully specified ActionScope: Project must be non-null, and InstanceId, TargetId, and PatternVersionId must be non-empty GUIDs.",
                nameof(scope));
    }
}
