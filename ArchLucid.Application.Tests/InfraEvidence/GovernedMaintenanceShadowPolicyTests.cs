using ArchLucid.Application.Alerts;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Scoping;

using FluentAssertions;

using static ArchLucid.Application.Alerts.GovernedMaintenanceShadowPolicy;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class GovernedMaintenanceShadowPolicyTests
{
    private static readonly DateTimeOffset Start = new(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);
    private static readonly ProjectScopeKey Scope = ProjectScopeKey.Create(Id(1), Id(2), Id(3));

    [Fact]
    public void Overlapping_active_approvals_for_same_revision_keep_ordinary_path()
    {
        Subject subject = Subject();
        PinnedOperationalSafetyPolicy policy = Policy();
        Approval primary = Approval(Start, Start.AddHours(1));
        Approval overlapping = primary with { Change = Id(55), StartsUtc = Start.AddMinutes(30), EndsUtc = Start.AddHours(2) };
        DeploymentEvidence proof = Proof(Start.AddMinutes(10));

        Decision decision = Evaluate(subject, policy, [primary, overlapping], approvalsComplete: true, proof, Start.AddMinutes(15));

        decision.State.Should().Be(Disposition.OrdinaryPath);
        decision.Reason.Should().Be("overlapping-approvals");
    }

    [Fact]
    public void Persistent_condition_at_recheck_escalates_at_deadline()
    {
        Subject subject = Subject();
        Approval original = Approval(Start, Start.AddMinutes(30));
        DeploymentEvidence persistent = Proof(Start.AddMinutes(5)) with { Condition = MaintenanceCondition.VerifiedPersistent };
        DateTimeOffset due = Start.AddMinutes(20);

        Decision decision = Recheck(subject, original, persistent, due, Start.AddMinutes(21), policyStillPermits: true);

        decision.State.Should().Be(Disposition.Escalate);
        decision.Reason.Should().Be("persistent-or-window-overrun");
    }

    private static Subject Subject() => new(Scope, Id(4), "checkout", Id(5), Id(6), Id(7),
        Contracts.Alerts.AlertSeverity.Warning, FindingSeverity.Warning, false);

    private static Approval Approval(DateTimeOffset from, DateTimeOffset to) => new(
        Scope,
        "checkout",
        Id(5),
        Id(6),
        Id(7),
        Id(8),
        Id(9),
        Id(10),
        Policy().Pin,
        Start.AddHours(-1),
        from,
        to,
        true,
        false);

    private static DeploymentEvidence Proof(DateTimeOffset observed) => new(
        Scope,
        Id(5),
        Id(6),
        Id(7),
        Id(8),
        Id(10),
        Id(11),
        observed,
        Start.AddHours(1),
        MaintenanceCondition.VerifiedTransitional);

    private static PinnedOperationalSafetyPolicy Policy() =>
        OperationalSafetyPolicyRules.Resolve(new(Scope.TenantId, Scope.WorkspaceId, Scope.ProjectId), "checkout",
            new(Id(16), new(CriticalService: false, MaintenanceWindows: [new(Start, Start.AddHours(3))])), null);

    private static Guid Id(int value) => new(value, 0, 0, new byte[8]);
}