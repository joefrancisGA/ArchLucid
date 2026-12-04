using ArchLucid.Application.Alerts;
using ArchLucid.Application.Governance.RiskExceptions;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class GovernedAdvisoryPreviewTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 4, 1, 0, 0, TimeSpan.Zero);
    private static readonly ProjectScopeKey Scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    [Fact]
    public void Window_is_half_open_and_earlier_evidence_expiry_also_requires_reassessment()
    {
        var window = Window();
        var proof = Evidence();
        Assert.Equal(MaintenanceNoticeDisposition.Unchanged, Evaluate(Start.AddTicks(-1), proof).Disposition);
        Assert.Equal(MaintenanceNoticeDisposition.CoalesceUntilRecheck, Evaluate(Start, proof).Disposition);
        Assert.Equal(MaintenanceNoticeDisposition.CoalesceUntilRecheck, Evaluate(window.EndsAt.AddTicks(-1), proof).Disposition);
        Assert.Equal(MaintenanceNoticeDisposition.ReassessNow, Evaluate(window.EndsAt, proof).Disposition);

        DateTimeOffset earlier = Start.AddMinutes(3);
        var earlyProof = proof with { ValidUntil = earlier };
        Assert.Equal(earlier, Evaluate(Start, earlyProof).RecheckAt);
        Assert.Equal(MaintenanceNoticeDisposition.ReassessNow, Evaluate(earlier, earlyProof).Disposition);
    }

    [Fact]
    public void Critical_mandatory_unverified_and_foreign_events_keep_the_normal_path()
    {
        var now = Start.AddMinutes(2);
        var proof = Evidence();
        Assert.Equal(MaintenanceNoticeDisposition.Unchanged, Evaluate(now, proof, FindingSeverity.Critical).Disposition);
        Assert.Equal(MaintenanceNoticeDisposition.Unchanged, Evaluate(now, proof, mandatory: true).Disposition);
        Assert.Equal(MaintenanceNoticeDisposition.Unchanged, Evaluate(now, proof with { ResourceId = "another" }).Disposition);
        Assert.Equal(MaintenanceNoticeDisposition.Unchanged, Evaluate(now, proof with { ChangeId = "different-change" }).Disposition);
        Assert.Equal(MaintenanceNoticeDisposition.Unchanged, Evaluate(now, proof with { Condition = MaintenanceCondition.Unknown }).Disposition);
        Assert.Equal(MaintenanceNoticeDisposition.Unchanged, Evaluate(now, proof with { Condition = MaintenanceCondition.VerifiedResolved }).Disposition);
        Assert.Equal(MaintenanceNoticeDisposition.Unchanged, Evaluate(now, proof with { Condition = MaintenanceCondition.VerifiedPersistent }).Disposition);
    }

    [Fact]
    public void Review_queue_deduplicates_waivers_preserves_severity_and_does_not_change_waivers()
    {
        var primary = Waiver(Scope, "important");
        var secondary = Waiver(Scope, "less");
        var expired = Waiver(Scope, "expired", Start);
        var foreignProject = ProjectScopeKey.Create(Scope.TenantId, Scope.WorkspaceId, Guid.NewGuid());
        var foreign = Waiver(foreignProject, "foreign");
        var failed = Signal(primary, FindingSeverity.Critical, ReconsiderationTrigger.VerifiedConditionFailure);
        var rows = WaiverReconsiderationPreview.Plan(Scope, [primary, secondary, expired, foreign], [
            failed, failed, failed with { ControlRevision = "rev-3" },
            Signal(secondary, FindingSeverity.Warning, ReconsiderationTrigger.ConditionsUnverified),
            Signal(expired, FindingSeverity.Critical, ReconsiderationTrigger.VerifiedConditionFailure),
            Signal(foreign, FindingSeverity.Critical, ReconsiderationTrigger.VerifiedConditionFailure) with { Scope = foreignProject },
        ], Start);

        Assert.Equal([primary.RiskExceptionId, secondary.RiskExceptionId], rows.Select(row => row.WaiverId).ToArray());
        Assert.Equal(["rev-2", "rev-3"], rows[0].ControlRevisions);
        Assert.Equal(FindingSeverity.Critical, rows[0].HighestObservedSeverity);
        Assert.Equal(ReconsiderationTrigger.VerifiedConditionFailure, rows[0].Trigger);
        Assert.Equal(RiskExceptionStatus.Active, primary.Status);
    }

    [Fact]
    public void Conflicting_current_signals_cannot_be_previewed_as_a_verified_failure()
    {
        var waiver = Waiver(Scope, "finding");
        var failed = Signal(waiver, FindingSeverity.Warning, ReconsiderationTrigger.VerifiedConditionFailure);
        var rows = WaiverReconsiderationPreview.Plan(Scope, [waiver], [
            failed with { ValidUntil = Start },
            failed with { FindingId = "different" },
            failed, failed with { Trigger = ReconsiderationTrigger.ConditionsUnverified },
        ], Start);

        Assert.Equal(ReconsiderationTrigger.ConditionsUnverified, Assert.Single(rows).Trigger);
    }

    [Fact]
    public void Refresh_after_expiry_removes_only_the_expired_candidate_and_retains_the_prior_review()
    {
        var clock = new Microsoft.Extensions.Time.Testing.FakeTimeProvider(Start);
        var expiring = Waiver(Scope, "expiring", Start.AddMinutes(2));
        var unaffected = Waiver(Scope, "unaffected");
        RiskExceptionRecord[] waivers = [expiring, unaffected];
        var retained = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(waivers);
        WaiverReconsiderationSignal[] signals = [
            Signal(expiring, FindingSeverity.Critical, ReconsiderationTrigger.VerifiedConditionFailure),
            Signal(unaffected, FindingSeverity.Warning, ReconsiderationTrigger.ConditionsUnverified),
        ];
        var before = WaiverReconsiderationPreview.Plan(Scope, waivers, signals, clock.GetUtcNow());
        Assert.Equal([expiring.RiskExceptionId, unaffected.RiskExceptionId], before.Select(row => row.WaiverId));

        clock.Advance(TimeSpan.FromMinutes(2) + TimeSpan.FromTicks(1));
        var after = WaiverReconsiderationPreview.Plan(Scope, waivers, signals, clock.GetUtcNow());
        var current = Assert.Single(after);
        Assert.Equal(unaffected.RiskExceptionId, current.WaiverId);
        Assert.Equal(before[1].HighestObservedSeverity, current.HighestObservedSeverity);
        Assert.Equal(before[1].ControlRevisions, current.ControlRevisions);
        Assert.Equal(before[1].Trigger, current.Trigger);
        Assert.Equal(ReconsiderationTrigger.VerifiedConditionFailure, before[0].Trigger);
        Assert.Equal(retained, System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(waivers));
    }

    private static AuthorizedMaintenanceWindow Window() => new(
        Scope, "resource-a", "change-a", "approval-a", Start, Start.AddMinutes(20), true);

    private static MaintenanceConditionEvidence Evidence() => new(
        Scope, "resource-a", "change-a", Start, Start.AddMinutes(30), MaintenanceCondition.VerifiedTransitional);

    private static MaintenanceNoticePreview Evaluate(DateTimeOffset now, MaintenanceConditionEvidence evidence,
        FindingSeverity severity = FindingSeverity.Warning, bool mandatory = false) =>
        GovernedMaintenanceNoticePreview.Evaluate(Scope, "resource-a", severity, mandatory, Window(), evidence, now);

    private static RiskExceptionRecord Waiver(ProjectScopeKey scope, string finding, DateTimeOffset? expiry = null) => new()
    {
        RiskExceptionId = Guid.NewGuid(), TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId,
        FindingId = finding, Status = RiskExceptionStatus.Active, CreatedAtUtc = Start.AddDays(-1),
        ExpiresAtUtc = expiry ?? Start.AddDays(1),
    };

    private static WaiverReconsiderationSignal Signal(RiskExceptionRecord waiver, FindingSeverity severity,
        ReconsiderationTrigger trigger) =>
        new(Scope, waiver.RiskExceptionId, waiver.FindingId, "rev-2", Start.AddMinutes(-1),
            Start.AddMinutes(10), severity, trigger);
}
