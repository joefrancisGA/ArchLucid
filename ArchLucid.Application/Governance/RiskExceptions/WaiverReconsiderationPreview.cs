using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Governance.RiskExceptions;

internal enum ReconsiderationTrigger { ConditionsUnverified, MaterialChange, VerifiedConditionFailure }
internal sealed record WaiverReconsiderationSignal(ProjectScopeKey Scope, Guid WaiverId, string FindingId,
    string ControlRevision, DateTimeOffset ObservedAt, DateTimeOffset ValidUntil, FindingSeverity CurrentSeverity,
    ReconsiderationTrigger Trigger);
internal sealed record WaiverReconsiderationCandidate(Guid WaiverId, string FindingId,
    FindingSeverity HighestObservedSeverity, ReconsiderationTrigger Trigger, IReadOnlyList<string> ControlRevisions);

/// <summary>
/// Orders already authorized, current condition signals for human review. Neither expiry
/// reminders nor waiver writes are performed here. No result can suppress a finding.
/// </summary>
internal static class WaiverReconsiderationPreview
{
    internal static IReadOnlyList<WaiverReconsiderationCandidate> Plan(ProjectScopeKey scope,
        IReadOnlyList<RiskExceptionRecord> waivers, IReadOnlyList<WaiverReconsiderationSignal> signals, DateTimeOffset now)
    {
        var active = waivers.Where(waiver => waiver.RiskExceptionId != Guid.Empty
                && scope.Matches(waiver.TenantId, waiver.WorkspaceId, waiver.ProjectId))
            .GroupBy(waiver => waiver.RiskExceptionId)
            .Where(group => group.Count() == 1)
            .Select(group => group.Single())
            .Where(row => row.Status == RiskExceptionStatus.Active && row.ExpiresAtUtc > now
                && !string.IsNullOrWhiteSpace(row.FindingId))
            .ToDictionary(row => row.RiskExceptionId);

        var result = signals.Where(signal => signal.Scope == scope
                && active.TryGetValue(signal.WaiverId, out var waiver) && signal.FindingId == waiver.FindingId
                && !string.IsNullOrWhiteSpace(signal.ControlRevision) && signal.ObservedAt >= waiver.CreatedAtUtc
                && signal.ObservedAt <= now && signal.ValidUntil > now && Enum.IsDefined(signal.CurrentSeverity)
                && Enum.IsDefined(signal.Trigger))
            .GroupBy(signal => (signal.WaiverId, signal.FindingId))
            .Select(group =>
            {
                // Conflicting evidence at the same control revision needs review, not a confirmed invalidity claim.
                var revisions = group.GroupBy(signal => signal.ControlRevision, StringComparer.Ordinal).ToArray();
                var strongest = revisions.Max(rows => rows.Select(row => row.Trigger).Distinct().Take(2).Count() == 1
                    ? rows.First().Trigger : ReconsiderationTrigger.ConditionsUnverified);
                return new WaiverReconsiderationCandidate(group.Key.WaiverId, group.Key.FindingId,
                    group.Max(row => row.CurrentSeverity), strongest,
                    Array.AsReadOnly(revisions.Select(rows => rows.Key).Order(StringComparer.Ordinal).ToArray()));
            })
            .OrderByDescending(row => row.HighestObservedSeverity)
            .ThenByDescending(row => row.Trigger).ThenBy(row => row.WaiverId).ToArray();
        return Array.AsReadOnly(result);
    }
}
