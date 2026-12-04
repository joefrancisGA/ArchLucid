using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.Alerts;
using ArchLucid.Contracts.Alerts.Delivery;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Scoping;

using static ArchLucid.Application.Alerts.GovernedMaintenanceShadowJournal;
using static ArchLucid.Application.Alerts.GovernedMaintenanceShadowPolicy;

namespace ArchLucid.Application.Alerts;

internal interface IMaintenanceShadowEvidenceReader
{
    Task<GovernedMaintenanceShadowCohort.Source?> ReadAsync(GovernedMaintenanceShadowCohort.Target target, CancellationToken ct);
}

/// <summary>One bounded project-owned shadow pass. It never calls the alert dispatcher or manages live work.</summary>
internal sealed class GovernedMaintenanceShadowCohort(
    IScopeContextProvider scopes, IMaintenanceShadowEvidenceReader evidence, GovernedMaintenanceShadowJournal journal,
    GovernedMaintenanceShadowReview review, OperationalSafetyPolicySettings settings,
    IAlertActionLoopReader ordinaryDelivery, TimeProvider clock)
{
    internal const int MaxTargets = 32;
    private static readonly TimeSpan Budget = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan MaxObservationAge = TimeSpan.FromHours(24);

    internal sealed record Target(ProjectScopeKey Scope, Guid Alert, string Service, Guid Resource, Guid Change, Guid Revision);
    internal sealed record Source(FindingSeverity Severity, bool Mandatory, IReadOnlyList<Approval> Approvals,
        bool ApprovalsComplete, DeploymentEvidence? Deployment);

    internal sealed record Row(Guid Alert, bool Rechecked, Disposition Prediction, WriteStatus Audit,
        bool HasOrdinaryDeliveryAttempt, bool HadOrdinaryDeliverySuccess, bool ProtectedNotice, bool ProtectionMismatch);

    internal sealed record Pass(IReadOnlyList<Row> Rows, bool Complete, string Reason)
    {
        // A missing attempt is not proof of deferral and a failed attempt is not successful delivery.
        internal bool ProtectedOrdinaryDeliveryVerified => Complete && Rows.Any(row => row.ProtectedNotice) &&
            Rows.Where(row => row.ProtectedNotice).All(row =>
                row.HadOrdinaryDeliverySuccess && row.Audit != WriteStatus.Unavailable && !row.ProtectionMismatch);
    }

    internal async Task<Pass> RunOnceAsync(ProjectScopeKey project, IReadOnlyList<Target> targets,
        DateTimeOffset observationStartedUtc, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(targets);
        ct.ThrowIfCancellationRequested();
        var started = clock.GetUtcNow();
        if (!Utc(observationStartedUtc) || observationStartedUtc > started || started - observationStartedUtc > MaxObservationAge ||
            targets.Count is < 1 or > MaxTargets || targets.Any(t => t is null || t.Scope != project || !Valid(t)) ||
            targets.Select(t => t.Alert).Distinct().Count() != targets.Count || !Active(project))
            return new([], false, "invalid-or-inactive-cohort");

        List<Row> rows = [];
        using var deadline = new CancellationTokenSource(Budget, clock);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, deadline.Token);
        try
        {
            foreach (var target in targets)
            {
                linked.Token.ThrowIfCancellationRequested();
                if (!Active(project))
                    return new(rows.AsReadOnly(), false, "cohort-scope-changed");

                var trusted = await evidence.ReadAsync(target, linked.Token).WaitAsync(linked.Token);
                if (!Active(project))
                    return new(rows.AsReadOnly(), false, "cohort-scope-changed");
                var subject = new Subject(project, target.Alert, target.Service, target.Resource, target.Change, target.Revision,
                    AlertSeverity.Warning, trusted?.Severity ?? FindingSeverity.Critical, trusted?.Mandatory);
                var ticket = await journal.ReadTicketAsync(subject, linked.Token).WaitAsync(linked.Token);
                var observed = trusted?.Deployment;
                if (!Active(project))
                    return new(rows.AsReadOnly(), false, "cohort-scope-changed");
                var policy = (await settings.ReadAsync(subject.Service, linked.Token).WaitAsync(linked.Token)).Effective;
                DateTimeOffset now = clock.GetUtcNow();
                bool recheck = ticket is not null && (policy.Pin != ticket.PolicyPin || ShouldRecheck(subject, trusted, ticket, now));
                var result = await review.ReviewAsync(subject, new(policy, trusted?.Approvals ?? [],
                    trusted?.ApprovalsComplete == true, observed), recheck, linked.Token).WaitAsync(linked.Token);
                var active = scopes.GetCurrentScope();
                if (!project.Matches(active.TenantId, active.WorkspaceId, active.ProjectId))
                    return new(rows.AsReadOnly(), false, "cohort-scope-changed");

                // Root route and delivery records stay untouched. Only scoped, already observed attempts are compared.
                var delivery = await ordinaryDelivery.GetAsync(target.Alert, active, linked.Token).WaitAsync(linked.Token);
                if (!Active(project))
                    return new(rows.AsReadOnly(), false, "cohort-scope-changed");
                var observedUntil = clock.GetUtcNow();
                var attempts = delivery is { } current && current.AlertId == target.Alert
                    ? current.DeliveryAttempts.Where(a => Utc(a.AttemptedUtc) && a.AttemptedUtc >= observationStartedUtc &&
                        a.AttemptedUtc <= observedUntil).ToArray()
                    : [];
                bool isProtected = ProtectedNotice(subject) || result.Preview.Reason == "severity-or-mandatory-bypass";
                rows.Add(new(target.Alert, recheck, result.Preview.State, result.Audit, attempts.Length > 0,
                    attempts.Any(attempt => attempt.Status == AlertDeliveryAttemptStatus.Succeeded),
                    isProtected, isProtected && result.Preview.State == Disposition.WouldCoalesce));
            }
        }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested && !ct.IsCancellationRequested)
        {
            return new(rows.AsReadOnly(), false, "cohort-budget-exhausted");
        }
        ct.ThrowIfCancellationRequested();
        return new(rows.AsReadOnly(), true, "shadow-observation-only");
    }

    internal static bool ShouldRecheck(Subject subject, Source? trusted, Ticket ticket, DateTimeOffset now)
    {
        if (now >= ticket.RecheckUtc || ProtectedNotice(subject) || trusted is not { ApprovalsComplete: true } ||
            trusted.Approvals.Count > MaxApprovals)
            return true;
        var matching = trusted.Approvals.Where(a => a is not null && a.Scope == subject.Scope && a.Service == subject.Service &&
            a.Resource == subject.Resource && a.Change == subject.Change && a.Revision == subject.Revision).Take(2).ToArray();
        if (matching.Length != 1 || matching[0].Revoked || !matching[0].AllowsCoalescing ||
            matching[0].ApprovalReceipt != ticket.ApprovalReceipt || matching[0].PolicyPin != ticket.PolicyPin ||
            matching[0].Deployment != ticket.Deployment)
            return true;
        return trusted.Deployment is not { Condition: MaintenanceCondition.VerifiedTransitional } current ||
            current.ApprovalReceipt != ticket.ApprovalReceipt || current.Deployment != ticket.Deployment ||
            current.ValidUntilUtc <= now;
    }

    internal static bool Valid(Target t) => t.Alert != Guid.Empty && t.Resource != Guid.Empty && t.Change != Guid.Empty &&
        t.Revision != Guid.Empty && OperationalSafetyPolicyRules.IsValidServiceId(t.Service);

    private bool Active(ProjectScopeKey p)
    {
        var active = scopes.GetCurrentScope();
        return p.Matches(active.TenantId, active.WorkspaceId, active.ProjectId);
    }
}
