using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.Alerts;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;

using static ArchLucid.Application.Alerts.GovernedMaintenanceShadowJournal;
using static ArchLucid.Application.Alerts.GovernedMaintenanceShadowPolicy;

namespace ArchLucid.Application.Alerts;

/// <summary>Connects retained alerts and effective settings to a durable shadow review, never to a delivery channel.</summary>
internal sealed class GovernedMaintenanceShadowReview(IAlertRecordRepository alerts, IScopeContextProvider scopes,
    GovernedMaintenanceShadowJournal journal, TimeProvider clock)
{
    internal sealed record AuthorizedInputs(PinnedOperationalSafetyPolicy Policy, IReadOnlyList<Approval> Approvals,
        bool ApprovalsComplete, DeploymentEvidence? Observation);

    internal sealed record Result(Decision Preview, WriteStatus Audit);

    internal async Task<Result> ReviewWithEffectiveSettingsAsync(Subject subject,
        OperationalSafetyPolicySettings settings, IReadOnlyList<Approval> approvals, bool approvalsComplete,
        DeploymentEvidence? evidence, bool recheck, CancellationToken ct)
    {
        if (!ValidSubject(subject) || !Active(subject.Scope))
            return Unavailable();
        var resolved = await settings.ReadAsync(subject.Service, ct);
        return await ReviewAsync(subject, new(resolved.Effective, approvals, approvalsComplete, evidence), recheck, ct);
    }

    // Only an authorized application caller supplies approvals and evidence. Never bind this input from a request body.
    internal async Task<Result> ReviewAsync(Subject requested, AuthorizedInputs input, bool recheck, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var active = scopes.GetCurrentScope();
        if (!ValidSubject(requested) || !Matches(requested.Scope, active))
            return Unavailable();
        var row = await alerts.GetByIdAsync(active, requested.AlertId, ct);
        if (row is null || row.AlertId != requested.AlertId ||
            !requested.Scope.Matches(row.TenantId, row.WorkspaceId, row.ProjectId) || !Active(requested.Scope))
            return Unavailable();

        // Trust the scoped, stored alert severity. Caller-supplied severity can never lower it.
        var subject = requested with { AlertSeverity = row.Severity };
        var ticket = await journal.ReadTicketAsync(subject, ct);
        var completed = ProtectedNotice(subject) || ticket is null ? null : await journal.ReadCompletedAsync(subject, ct);
        if (!Active(subject.Scope))
            return Unavailable();
        DeploymentEvidence? observed = input.Observation;
        DateTimeOffset now = clock.GetUtcNow();
        Decision decision;

        if (completed is not null)
        {
            if (observed is null || observed.EvidenceReceipt == completed.EvidenceReceipt ||
                observed.ObservedUtc <= completed.CompletedUtc)
                return new(completed.Decision, WriteStatus.AlreadyRecorded);
            // New evidence after the shadow cycle closed takes the ordinary path. A historical
            // preview recovery does not clear or protect a new finding from that path.
            decision = new(Disposition.OrdinaryPath, "new-evidence-after-shadow-completion");
        }
        else if (!recheck)
        {
            decision = Evaluate(subject, input.Policy, input.Approvals, input.ApprovalsComplete, observed, now);
            if (decision is { State: Disposition.WouldCoalesce, RecheckUtc: DateTimeOffset due } && observed is { } proof)
            {
                if (!Active(subject.Scope))
                    return Unavailable();
                var saved = await journal.RecordTicketAsync(subject,
                    new(SubjectPin(subject), proof.ApprovalReceipt, proof.Deployment, input.Policy.Pin,
                        proof.EvidenceReceipt, proof.ObservedUtc, due), now, ct);
                if (!Active(subject.Scope))
                    return Unavailable();
                var original = saved == WriteStatus.Unavailable ? null : await journal.ReadTicketAsync(subject, ct);
                decision = original is null ? new(Disposition.OrdinaryPath, "shadow-ticket-unavailable")
                    : original.PolicyPin != input.Policy.Pin || original.ApprovalReceipt != proof.ApprovalReceipt ||
                      original.Deployment != proof.Deployment
                        ? new(Disposition.Reassess, "stored-approval-binding-changed")
                        : new(original.RecheckUtc <= now ? Disposition.Reassess : Disposition.WouldCoalesce,
                            "retain-original-recheck", original.RecheckUtc);
            }
        }
        else
        {
            if (ticket is null)
                decision = new(Disposition.OrdinaryPath, "shadow-ticket-unavailable");
            else
            {
                var permitted = Evaluate(subject, input.Policy, input.Approvals, input.ApprovalsComplete, observed, now);
                var candidates = input.Approvals.Take(MaxApprovals + 1).Where(a => a is not null && a.Scope == subject.Scope &&
                    a.Service == subject.Service && a.Resource == subject.Resource && a.Change == subject.Change &&
                    a.Revision == subject.Revision && a.ApprovalReceipt == ticket.ApprovalReceipt &&
                    a.Deployment == ticket.Deployment).ToArray();

                // Avoid coupling recheck behavior to free-form reason strings returned by Evaluate(...).
                // Instead, derive the relevant disqualifiers directly from local/structured data.
                var hasOverlappingApprovals = candidates.Length > 1;
                var hasMalformedApproval = candidates.Length != 1;

                var original = candidates.Length == 1 ? candidates[0] : null;
                bool stillPermitted = input.ApprovalsComplete && input.Approvals.Count <= MaxApprovals &&
                    input.Policy.Pin == ticket.PolicyPin && original is { } approval &&
                    approval.PolicyPin == ticket.PolicyPin && approval.AllowsCoalescing &&
                    PolicyMatches(subject, input.Policy) && WithinPolicy(approval, input.Policy) &&
                    !hasOverlappingApprovals && !hasMalformedApproval;
                // A prior receipt, even one relabeled as resolved, cannot close this review.
                if (observed is { } evidence && (evidence.EvidenceReceipt == ticket.InitialEvidence ||
                    evidence.ObservedUtc <= ticket.InitialObservedUtc))
                    observed = null;
                decision = Recheck(subject, original, observed, ticket.RecheckUtc, now, stillPermitted);
            }
        }

        if (!Active(subject.Scope))
            return Unavailable();
        var written = await journal.RecordDecisionAsync(subject, input.Policy.Pin,
            observed?.Scope == subject.Scope ? observed.EvidenceReceipt : null, decision, recheck, now, ct);

        if (written != WriteStatus.Unavailable && recheck &&
            decision.State is Disposition.Escalate or Disposition.VerifiedRecovery && Active(subject.Scope))
        {
            // Even if the alert becomes "protected" during a recheck, still record a terminal completion
            // so an existing shadow ticket can close deterministically.
            await journal.RecordCompletionAsync(subject, new(decision, observed?.EvidenceReceipt, now), ct);

            // Preserve prior behavior: protected notices avoid relying on completed-state reads.
            if (ProtectedNotice(subject))
                return new(decision, written);

            var winner = await journal.ReadCompletedAsync(subject, ct);
            if (winner is null)
                return new(new(Disposition.Reassess, "shadow-completion-not-readable"), WriteStatus.Unavailable);
            return new(winner.Decision, written);
        }

        return written == WriteStatus.Unavailable && decision.State == Disposition.WouldCoalesce
            ? new(new(Disposition.OrdinaryPath, "shadow-audit-unavailable"), written)
            : new(decision, written);
    }

    private bool Active(ProjectScopeKey project) => Matches(project, scopes.GetCurrentScope());
    private static bool Matches(ProjectScopeKey project, ScopeContext scope) =>
        project.Matches(scope.TenantId, scope.WorkspaceId, scope.ProjectId);
    private static Result Unavailable() => new(new(Disposition.OrdinaryPath, "alert-scope-unavailable"), WriteStatus.Unavailable);
}
