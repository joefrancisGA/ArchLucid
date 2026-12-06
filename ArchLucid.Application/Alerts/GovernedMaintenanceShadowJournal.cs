using System.Text.Json;

using ArchLucid.Application.Analysis;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Audit;
using ArchLucid.Persistence.Connections;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

using static ArchLucid.Application.Alerts.GovernedMaintenanceShadowPolicy;

namespace ArchLucid.Application.Alerts;

/// <summary>Durable, append-only preview custody. Neither entries nor results are delivery commands.</summary>
internal sealed class GovernedMaintenanceShadowJournal(
    IAuditRepository reader,
    IAuditService audit,
    IScopeContextProvider scopes,
    ILogger<GovernedMaintenanceShadowJournal>? logger = null)
{
    internal enum WriteStatus { Recorded, AlreadyRecorded, Unavailable }

    internal sealed record Ticket(string SubjectPin, Guid ApprovalReceipt, Guid Deployment, string PolicyPin, Guid InitialEvidence,
        DateTimeOffset InitialObservedUtc, DateTimeOffset RecheckUtc);
    internal sealed record Completion(Decision Decision, Guid? EvidenceReceipt, DateTimeOffset CompletedUtc);

    internal async Task<WriteStatus> RecordTicketAsync(Subject subject, Ticket ticket, DateTimeOffset now, CancellationToken ct)
    {
        if (!ValidSubject(subject) || !ValidTicket(ticket) || ticket.SubjectPin != SubjectPin(subject) ||
            !Utc(now) || now >= ticket.RecheckUtc)
            return WriteStatus.Unavailable;
        return await AppendOnceAsync(subject, AuditEventTypes.AlertMaintenanceShadowScheduled,
            Key(subject), ticket, now, ct);
    }

    internal async Task<Ticket?> ReadTicketAsync(Subject subject, CancellationToken ct)
    {
        var ticket = await ReadAsync<Ticket>(subject, AuditEventTypes.AlertMaintenanceShadowScheduled, ct);
        return ticket is not null && ValidTicket(ticket) && ticket.SubjectPin == SubjectPin(subject) ? ticket : null;
    }

    internal async Task<Completion?> ReadCompletedAsync(Subject subject, CancellationToken ct)
    {
        var completion = await ReadAsync<Completion>(subject, AuditEventTypes.AlertMaintenanceShadowCompleted, ct);
        return completion is { Decision.State: Disposition.Escalate or Disposition.VerifiedRecovery }
            && Utc(completion.CompletedUtc) ? completion : null;
    }

    internal async Task<WriteStatus> RecordCompletionAsync(Subject subject, Completion completion, CancellationToken ct)
    {
        if (!ValidSubject(subject) || completion.CompletedUtc == default || !Utc(completion.CompletedUtc))
            return WriteStatus.Unavailable;

        return await AppendOnceAsync(subject, AuditEventTypes.AlertMaintenanceShadowCompleted, Key(subject),
            completion, completion.CompletedUtc, ct);
    }

    private async Task<T?> ReadAsync<T>(Subject subject, string eventType, CancellationToken ct) where T : class
    {
        if (!ValidSubject(subject) || !Active(subject.Scope))
            return null;
        string key = Key(subject);

        if (await reader.HasCommittedEventAsync(subject.Scope, eventType, key, ct) != true || !Active(subject.Scope))
            return null;
        var rows = await reader.GetFilteredAsync(subject.Scope.TenantId, subject.Scope.WorkspaceId, subject.Scope.ProjectId,
            new AuditEventFilter { CorrelationId = key, EventType = eventType, IncludeDataJson = true, Take = 2 }, ct);

        if (!Active(subject.Scope) || rows.Count != 1 || rows[0] is not { } row || row.EventId != EventId(eventType, key) ||
            row.CorrelationId != key || row.EventType != eventType ||
            !subject.Scope.Matches(row.TenantId, row.WorkspaceId, row.ProjectId) || row.DataJson is not { Length: > 0 and <= 4096 })
            return null;
        try
        {
            return JsonSerializer.Deserialize<T>(row.DataJson);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    internal Task<WriteStatus> RecordDecisionAsync(Subject subject, string? policyPin, Guid? evidence,
        Decision decision, bool recheck, DateTimeOffset now, CancellationToken ct)
    {
        if (!ValidSubject(subject) || !Utc(now))
            return Task.FromResult(WriteStatus.Unavailable);
        var record = new
        {
            subject.AlertId, subject.Resource, subject.Change, subject.Revision, subject.AlertSeverity,
            FindingSeverity = subject.Severity.ToString(), subject.MandatoryNotice,
            PolicyPin = policyPin is { Length: 71 } ? policyPin : null,
            EvidenceReceipt = evidence, Decision = decision.State.ToString(), decision.Reason, decision.RecheckUtc,
            Recheck = recheck, ShadowOnly = true,
        };
        string correlation = AnalysisDependencyFingerprint.Digest(new { TicketKey = Key(subject), Decision = record });
        return AppendOnceAsync(subject, AuditEventTypes.AlertMaintenanceShadowDecision, correlation, record, now, ct);
    }

    private async Task<WriteStatus> AppendOnceAsync<T>(Subject subject, string eventType, string correlation,
        T data, DateTimeOffset now, CancellationToken ct)
    {
        if (!Active(subject.Scope))
            return WriteStatus.Unavailable;
        bool? existing = await reader.HasCommittedEventAsync(subject.Scope, eventType, correlation, ct);

        if (!Active(subject.Scope))
            return WriteStatus.Unavailable;

        if (existing is not false)
            return existing is true ? WriteStatus.AlreadyRecorded : WriteStatus.Unavailable;
        try
        {
            await DurableAuditLogRetry.LogOrThrowAsync(
                writeToken => audit.LogAsync(new AuditEvent
                {
                    EventId = EventId(eventType, correlation),
                    EventType = eventType,
                    CorrelationId = correlation,
                    OccurredUtc = now.UtcDateTime,
                    TenantId = subject.Scope.TenantId,
                    WorkspaceId = subject.Scope.WorkspaceId,
                    ProjectId = subject.Scope.ProjectId,
                    DataJson = JsonSerializer.Serialize(data),
                }, writeToken),
                logger ?? NullLogger<GovernedMaintenanceShadowJournal>.Instance,
                eventType,
                ct,
                maxAttempts: 1,
                auditEventTypeForMetrics: eventType);
            return WriteStatus.Recorded;
        }
        catch (Exception error) when (SqlExceptionErrorMetadata.TryRead(error, out var sql) && sql.Number is 2601 or 2627)
        {
            // The audit primary key closes concurrent append races; confirm the exact scoped winner.
            return Active(subject.Scope) && await reader.HasCommittedEventAsync(subject.Scope, eventType, correlation, ct) == true
                ? WriteStatus.AlreadyRecorded : WriteStatus.Unavailable;
        }
    }

    private static string Key(Subject subject) => AnalysisDependencyFingerprint.Digest(new
    {
        Kind = "maintenance-shadow-ticket-v1", subject.Scope, subject.AlertId, subject.Change, subject.Revision,
    });

    internal static string SubjectPin(Subject subject) => AnalysisDependencyFingerprint.Digest(new
    {
        Kind = "maintenance-shadow-subject-v1", subject.Scope, subject.AlertId, subject.Service, subject.Resource,
        subject.Change, subject.Revision,
    });

    private static Guid EventId(string eventType, string correlation) =>
        new(Convert.FromHexString(AnalysisDependencyFingerprint.Digest(new { eventType, correlation })[..32]));

    private bool Active(ProjectScopeKey scope)
    {
        var active = scopes.GetCurrentScope();
        return scope.Matches(active.TenantId, active.WorkspaceId, active.ProjectId);
    }

    private static bool ValidTicket(Ticket ticket) => ticket.ApprovalReceipt != Guid.Empty && ticket.Deployment != Guid.Empty &&
        ticket.InitialEvidence != Guid.Empty && ticket.PolicyPin is { Length: 71 } && ticket.PolicyPin.StartsWith("sha256:", StringComparison.Ordinal)
        && ticket.PolicyPin[7..].All(char.IsAsciiHexDigit) && Utc(ticket.InitialObservedUtc) && Utc(ticket.RecheckUtc)
        && ticket.RecheckUtc > ticket.InitialObservedUtc;
}
