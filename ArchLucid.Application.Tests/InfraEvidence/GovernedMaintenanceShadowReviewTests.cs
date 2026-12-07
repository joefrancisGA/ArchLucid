using System.Collections.Concurrent;
using System.Text.Json;

using ArchLucid.Application.Alerts;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.Alerts;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Audit;

using Microsoft.Extensions.Time.Testing;

using Moq;

using static ArchLucid.Application.Alerts.GovernedMaintenanceShadowJournal;
using static ArchLucid.Application.Alerts.GovernedMaintenanceShadowPolicy;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class GovernedMaintenanceShadowReviewTests
{
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly ProjectScopeKey Scope = ProjectScopeKey.Create(Id(1), Id(2), Id(3));
    private static readonly Subject Notice = new(Scope, Id(4), "checkout", Id(5), Id(6), Id(7),
        AlertSeverity.Warning, FindingSeverity.Warning, false);

    [Fact]
    public async Task Same_change_revision_has_one_durable_recheck_and_cannot_extend_it_after_restart()
    {
        var f = new Fixture();
        var first = await f.RunAsync();
        Assert.Equal(Disposition.WouldCoalesce, first.Preview.State);
        Assert.Equal(Start.AddMinutes(4), first.Preview.RecheckUtc);

        f.Clock.Advance(TimeSpan.FromMinutes(1));
        f.Input = f.Input with { Observation = Proof(Start.AddMinutes(1), Start.AddMinutes(19), id: 25) };
        var duplicate = await f.RunAsync();
        Assert.Equal(Start.AddMinutes(4), duplicate.Preview.RecheckUtc);
        Assert.Single(f.Records, e => e.EventType == AuditEventTypes.AlertMaintenanceShadowScheduled);

        f.Clock.Advance(TimeSpan.FromMinutes(3));
        var overrun = await f.RunAsync(recheck: true);
        Assert.Equal(Disposition.Escalate, overrun.Preview.State);
        Assert.Single(f.Records, e => e.EventType == AuditEventTypes.AlertMaintenanceShadowCompleted);
        var retried = await f.RunAsync(recheck: true);
        Assert.Equal(overrun.Preview, retried.Preview);
        Assert.Equal(WriteStatus.AlreadyRecorded, retried.Audit);
    }

    [Theory]
    [InlineData("foreign")]
    [InlineData("deployment")]
    [InlineData("wrong-revision")]
    [InlineData("unknown-condition")]
    [InlineData("overlap")]
    [InlineData("malformed")]
    [InlineData("expired")]
    [InlineData("freeze")]
    [InlineData("critical-service")]
    [InlineData("incomplete-approvals")]
    public async Task Incomplete_or_unsafe_assumptions_keep_the_ordinary_path(string scenario)
    {
        var f = new Fixture();
        var input = f.Input;
        var approval = Assert.Single(input.Approvals);
        var proof = input.Observation!;
        f.Input = scenario switch
        {
            "foreign" => input with { Observation = proof with { Scope = ProjectScopeKey.Create(Scope.TenantId, Scope.WorkspaceId, Id(55)) } },
            "deployment" => input with { Observation = proof with { Deployment = Id(55) } },
            "wrong-revision" => input with { Observation = proof with { Revision = Id(55) } },
            "unknown-condition" => input with { Observation = proof with { Condition = MaintenanceCondition.Unknown } },
            "overlap" => input with { Approvals = [approval, approval with { Change = Id(55) }] },
            "malformed" => input with { Approvals = [approval with { EndsUtc = approval.StartsUtc }] },
            "expired" => input with { Observation = proof with { ValidUntilUtc = Start } },
            "freeze" => input with { Policy = Policy(freeze: true) },
            "critical-service" => input with { Policy = Policy(critical: true) },
            _ => input with { ApprovalsComplete = false },
        };
        var result = await f.RunAsync();
        Assert.Equal(Disposition.OrdinaryPath, result.Preview.State);
        Assert.DoesNotContain(f.Records, e => e.EventType == AuditEventTypes.AlertMaintenanceShadowScheduled);
    }

    [Theory]
    [InlineData(AlertSeverity.Critical, false)]
    [InlineData(AlertSeverity.High, false)]
    [InlineData(AlertSeverity.Warning, true)]
    [InlineData(AlertSeverity.Warning, null)]
    public async Task Critical_high_mandatory_and_unclassified_notices_never_preview_deferral(string alertSeverity, bool? mandatory)
    {
        var f = new Fixture();
        f.Severity = alertSeverity;
        var result = await f.RunAsync(Notice with { MandatoryNotice = mandatory });
        Assert.Equal(Disposition.OrdinaryPath, result.Preview.State);
        Assert.DoesNotContain(f.Records, e => e.EventType == AuditEventTypes.AlertMaintenanceShadowScheduled);
    }

    [Fact]
    public async Task Early_cancellation_reassesses_without_waiting_for_original_due()
    {
        var f = new Fixture();
        await f.RunAsync();
        var approval = Assert.Single(f.Input.Approvals);
        f.Input = f.Input with { Approvals = [approval with { Revoked = true }] };
        var result = await f.RunAsync(recheck: true);
        Assert.Equal(Disposition.Escalate, result.Preview.State);
        Assert.Equal("approval-cancelled-or-changed", result.Preview.Reason);
    }

    [Fact]
    public async Task Verified_recovery_requires_a_new_receipt_and_cannot_override_new_critical_evidence()
    {
        var f = new Fixture();
        await f.RunAsync();
        f.Clock.Advance(TimeSpan.FromMinutes(1));
        f.Input = f.Input with { Observation = f.Input.Observation! with { Condition = MaintenanceCondition.VerifiedResolved } };
        Assert.Equal(Disposition.Reassess, (await f.RunAsync(recheck: true)).Preview.State);

        f.Input = f.Input with { Observation = Proof(Start.AddMinutes(1), Start.AddMinutes(10), 26) with
            { Condition = MaintenanceCondition.VerifiedResolved } };
        Assert.Equal(Disposition.VerifiedRecovery, (await f.RunAsync(recheck: true)).Preview.State);
        f.Clock.Advance(TimeSpan.FromMinutes(1));
        f.Input = f.Input with { Observation = Proof(Start.AddMinutes(2), Start.AddMinutes(10), 27) with
            { Condition = MaintenanceCondition.VerifiedPersistent } };
        Assert.Equal(Disposition.OrdinaryPath, (await f.RunAsync(recheck: true)).Preview.State);
        f.Severity = AlertSeverity.Critical;
        Assert.Equal(Disposition.Escalate, (await f.RunAsync(recheck: true)).Preview.State);
    }

    [Fact]
    public async Task No_committed_audit_custody_means_no_coalescing_preview()
    {
        var f = new Fixture { Available = false };
        var result = await f.RunAsync();
        Assert.Equal(Disposition.OrdinaryPath, result.Preview.State);
        Assert.Equal(WriteStatus.Unavailable, result.Audit);
        Assert.Empty(f.Records);
    }

    [Fact]
    public void Offline_manifest_policy_pin_drift_classifier_matches_expected_pass_rows()
    {
        using JsonDocument manifest = ReadFnd133Manifest();
        foreach (JsonElement row in manifest.RootElement.GetProperty("expectedPassRows").EnumerateArray())
        {
            string? stored = row.TryGetProperty("storedTicketPolicyPin", out var pin) && pin.ValueKind != JsonValueKind.Null
                ? pin.GetString() : null;
            Ticket? ticket = stored is null ? null : new("subject", Id(8), Id(10), stored, Id(11), Start, Start.AddMinutes(2));
            var disposition = Enum.Parse<Disposition>(row.GetProperty("preview").GetString()!);
            var effective = row.GetProperty("effectivePolicyPin").GetString()!;
            var classification = GovernedMaintenanceShadowTicketBinding.Classify(effective, ticket, disposition);
            JsonElement expect = row.GetProperty("expect");
            Assert.Equal(expect.GetProperty("coalescingPreviewAuthorized").GetBoolean(), classification.CoalescingPreviewAuthorized);
            Assert.Equal(expect.GetProperty("reason").GetString(), classification.Reason);
        }
    }

    [Fact]
    public void Policy_pin_classifier_rejects_blank_effective_pin_and_matches_canonical_case()
    {
        const string pin = "sha256:aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        Ticket ticket = new("subject", Id(8), Id(10), pin.ToUpperInvariant(), Id(11), Start, Start.AddMinutes(2));

        GovernedMaintenanceShadowTicketBinding.Classification blank =
            GovernedMaintenanceShadowTicketBinding.Classify("   ", null, Disposition.WouldCoalesce);
        Assert.False(blank.CoalescingPreviewAuthorized);
        Assert.Equal("effective-policy-pin-invalid", blank.Reason);

        GovernedMaintenanceShadowTicketBinding.Classification cased = GovernedMaintenanceShadowTicketBinding.Classify(
            "  " + pin.ToUpperInvariant() + "  ",
            ticket,
            Disposition.WouldCoalesce);
        Assert.True(cased.CoalescingPreviewAuthorized);
        Assert.Equal("stored-policy-pin-matches", cased.Reason);
    }

    [Fact]
    public void Policy_pin_classifier_rejects_non_coalescing_preview_and_invalid_stored_pin()
    {
        const string pin = "sha256:aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";

        GovernedMaintenanceShadowTicketBinding.Classification notCoalescing =
            GovernedMaintenanceShadowTicketBinding.Classify(pin, null, Disposition.Reassess);
        Assert.False(notCoalescing.CoalescingPreviewAuthorized);
        Assert.Equal("preview-not-coalescing", notCoalescing.Reason);

        Ticket badStored = new("subject", Id(8), Id(10), "not-a-pin", Id(11), Start, Start.AddMinutes(2));
        GovernedMaintenanceShadowTicketBinding.Classification storedInvalid =
            GovernedMaintenanceShadowTicketBinding.Classify(pin, badStored, Disposition.WouldCoalesce);
        Assert.False(storedInvalid.CoalescingPreviewAuthorized);
        Assert.Equal("stored-policy-pin-invalid", storedInvalid.Reason);
    }

    [Fact]
    public async Task Policy_pin_drift_on_a_stored_ticket_reassesses_instead_of_authorizing_coalescing()
    {
        var f = new Fixture();
        Assert.Equal(Disposition.WouldCoalesce, (await f.RunAsync()).Preview.State);

        var revised = OperationalSafetyPolicyRules.Resolve(new(Scope.TenantId, Scope.WorkspaceId, Scope.ProjectId), Notice.Service,
            new(Id(17), new(CriticalService: false, MaintenanceWindows: [new(Start, Start.AddHours(2))])), null);
        var approval = Assert.Single(f.Input.Approvals) with { PolicyPin = revised.Pin };
        f.Input = f.Input with { Policy = revised, Approvals = [approval] };
        var drifted = await f.RunAsync();
        Assert.Equal(Disposition.Reassess, drifted.Preview.State);
        Assert.Equal("stored-approval-binding-changed", drifted.Preview.Reason);
        Assert.False(GovernedMaintenanceShadowTicketBinding.TreatCoalescingPreviewAsAuthorized(
            revised.Pin,
            new("subject", Id(8), Id(10), Policy().Pin, Id(11), Start, Start.AddMinutes(2)),
            Disposition.WouldCoalesce));
    }

    [Fact]
    public async Task Foreign_scope_cannot_read_the_alert_or_write_an_audit_decision()
    {
        var f = new Fixture();
        var result = await f.RunAsync(Notice with { Scope = ProjectScopeKey.Create(Scope.TenantId, Scope.WorkspaceId, Id(99)) });
        Assert.Equal(Disposition.OrdinaryPath, result.Preview.State);
        Assert.Empty(f.Records);
        f.Alerts.VerifyNoOtherCalls();
    }

    private sealed class Fixture
    {
        private readonly Mock<IAuditRepository> reader = new(MockBehavior.Strict);
        private readonly Mock<IAuditService> audit = new(MockBehavior.Strict);
        private readonly Mock<IScopeContextProvider> scope = new(MockBehavior.Strict);
        private readonly ConcurrentDictionary<Guid, AuditEvent> records = new();
        internal Mock<IAlertRecordRepository> Alerts { get; } = new(MockBehavior.Strict);
        internal FakeTimeProvider Clock { get; } = new(Start);
        internal bool Available { get; set; } = true;
        internal string Severity { get; set; } = AlertSeverity.Warning;
        internal IReadOnlyCollection<AuditEvent> Records => records.Values.ToArray();
        internal GovernedMaintenanceShadowReview.AuthorizedInputs Input { get; set; }

        internal Fixture()
        {
            var policy = Policy();
            Input = new(policy, [new(Scope, Notice.Service, Notice.Resource, Notice.Change, Notice.Revision,
                Id(8), Id(9), Id(10), policy.Pin, Start.AddHours(-1), Start, Start.AddMinutes(20), true, false)],
                true, Proof(Start, Start.AddMinutes(4), 24));
            scope.Setup(x => x.GetCurrentScope()).Returns(new ScopeContext
                { TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId, ProjectId = Scope.ProjectId });
            Alerts.Setup(x => x.GetByIdAsync(It.IsAny<ScopeContext>(), Notice.AlertId, default)).ReturnsAsync(() =>
                new AlertRecord { AlertId = Notice.AlertId, TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId,
                    ProjectId = Scope.ProjectId, Severity = Severity });
            reader.Setup(x => x.HasCommittedEventAsync(Scope, It.IsAny<string>(), It.IsAny<string>(), default))
                .ReturnsAsync((ProjectScopeKey _, string type, string key, CancellationToken _) => Available
                    ? records.Values.Any(e => e.EventType == type && e.CorrelationId == key) : null);
            reader.Setup(x => x.GetFilteredAsync(Scope.TenantId, Scope.WorkspaceId, Scope.ProjectId, It.IsAny<AuditEventFilter>(), default))
                .ReturnsAsync((Guid _, Guid _, Guid _, AuditEventFilter filter, CancellationToken _) =>
                    records.Values.Where(e => e.EventType == filter.EventType && e.CorrelationId == filter.CorrelationId).Take(filter.Take).ToArray());
            audit.Setup(x => x.LogAsync(It.IsAny<AuditEvent>(), default)).Callback((AuditEvent e, CancellationToken _) =>
            {
                Assert.True(Scope.Matches(e.TenantId, e.WorkspaceId, e.ProjectId));
                Assert.True(records.TryAdd(e.EventId, e));
            }).Returns(Task.CompletedTask);
        }

        // Reconstruct the application and journal per call; only the scoped audit store survives.
        internal Task<GovernedMaintenanceShadowReview.Result> RunAsync(Subject? subject = null, bool recheck = false) =>
            new GovernedMaintenanceShadowReview(Alerts.Object, scope.Object, new(reader.Object, audit.Object, scope.Object), Clock)
                .ReviewAsync(subject ?? Notice, Input, recheck, default);
    }

    private static PinnedOperationalSafetyPolicy Policy(bool freeze = false, bool critical = false) =>
        OperationalSafetyPolicyRules.Resolve(new(Scope.TenantId, Scope.WorkspaceId, Scope.ProjectId), Notice.Service,
            new(Id(16), new(CriticalService: critical, MaintenanceWindows: [new(Start, Start.AddHours(1))],
                ChangeFreezes: freeze ? [new(Start.AddMinutes(3), Start.AddMinutes(5))] : null)), null);

    private static DeploymentEvidence Proof(DateTimeOffset observed, DateTimeOffset expiry, int id) =>
        new(Scope, Notice.Resource, Notice.Change, Notice.Revision, Id(8), Id(10), Id(id), observed, expiry,
            MaintenanceCondition.VerifiedTransitional);

    private static Guid Id(int index) => new(index, 0, 0, new byte[8]);

    private static JsonDocument ReadFnd133Manifest() =>
        AssuranceFixtureReader.ReadJson("fnd133", "cohort-enrollment-manifest.json");
}
