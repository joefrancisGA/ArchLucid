using ArchLucid.Application.Alerts;
using ArchLucid.Contracts.Alerts;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Scoping;

using FluentAssertions;

using static ArchLucid.Application.Alerts.GovernedMaintenanceShadowJournal;
using static ArchLucid.Application.Alerts.GovernedMaintenanceShadowPolicy;

using CohortTarget = ArchLucid.Application.Alerts.GovernedMaintenanceShadowCohort.Target;
using static ArchLucid.Application.Alerts.GovernedMaintenanceShadowCohort;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class GovernedMaintenanceShadowCohortTests
{
    private static readonly DateTimeOffset Start = new(2026, 4, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly ProjectScopeKey Scope = ProjectScopeKey.Create(Id(1), Id(2), Id(3));
    private static readonly CohortTarget Eligible = new(Scope, Id(4), "checkout", Id(5), Id(6), Id(7));

    [Fact]
    public void ShouldRecheck_when_policy_pin_drifts_from_ticket()
    {
        Subject subject = new(Scope, Eligible.Alert, Eligible.Service, Eligible.Resource, Eligible.Change, Eligible.Revision,
            AlertSeverity.Warning, FindingSeverity.Warning, false);
        Ticket ticket = new("pin-b", Id(8), Id(10), "sha256:" + new string('a', 64), Id(11), Start, Start.AddMinutes(5));
        Approval approval = new(Scope, "checkout", Id(5), Id(6), Id(7), Id(8), Id(9), Id(10), "pin-a", Start.AddHours(-1), Start,
            Start.AddHours(1), true, false);
        Source trusted = new(FindingSeverity.Warning, false, [approval], true, Proof(Start));

        ShouldRecheck(subject, trusted, ticket, Start.AddMinutes(2)).Should().BeTrue();
    }

    [Fact]
    public void ShouldRecheck_after_ticket_due()
    {
        Subject subject = new(Scope, Eligible.Alert, Eligible.Service, Eligible.Resource, Eligible.Change, Eligible.Revision,
            AlertSeverity.Warning, FindingSeverity.Warning, false);
        Ticket ticket = new("pin-a", Id(8), Id(10), "sha256:" + new string('a', 64), Id(11), Start, Start.AddMinutes(5));
        Approval approval = new(Scope, "checkout", Id(5), Id(6), Id(7), Id(8), Id(9), Id(10), "pin-a", Start.AddHours(-1), Start,
            Start.AddHours(1), true, false);
        Source trusted = new(FindingSeverity.Warning, false, [approval], true, Proof(Start));

        ShouldRecheck(subject, trusted, ticket, Start.AddMinutes(6)).Should().BeTrue();
    }

    private static DeploymentEvidence Proof(DateTimeOffset observed) =>
        new(Scope, Id(5), Id(6), Id(7), Id(8), Id(10), Id(11), observed, Start.AddHours(1), MaintenanceCondition.VerifiedTransitional);

    private static Guid Id(int value) => new(value, 0, 0, new byte[8]);
}