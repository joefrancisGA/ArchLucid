using ArchLucid.Application.Governance.RiskExceptions;
using ArchLucid.Application.TerraformAdvisory;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Scoping;

using Xunit;

namespace ArchLucid.Application.Tests.TerraformAdvisory;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class TerraformAndWaiverEvidenceTests
{
    [Fact]
    public void TerraformModuleFixtureSeparatesSharedDeclarationFromMatchingSymptoms()
    {
        ProjectScopeKey project = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var snapshot = Guid.NewGuid();
        // Synthetic resolved Terraform observations: a and b inherit module.shared.var.log_retention;
        // c has the same symptom but its own declaration, and d has no verified origin.
        var shared = new TerraformVerifiedSource("fixture-rev", "module.shared", "var.log_retention");
        TerraformControlObservation Row(string address, TerraformVerifiedSource? source) =>
            new(project, snapshot, address, "retention", "short-retention", true, source);
        var a = Row("module.shared.azurerm_log_analytics_workspace.a", shared);
        var b = Row("module.shared.azurerm_log_analytics_workspace.b", shared);
        var c = Row("module.peer.azurerm_log_analytics_workspace.c", shared with { ModuleInstanceAddress = "module.peer" });

        var attribution = Assert.Single(TerraformSharedSourceAttribution.FindSharedSources(project, snapshot, new[]
        {
            a, b, c, Row("unbound", null), Row("override", shared) with { FromInheritedSetting = false },
            Row("other-snapshot", shared) with { SnapshotId = Guid.NewGuid() },
        }));
        Assert.Equal(new[] { a.ResourceAddress, b.ResourceAddress }, attribution.ResourceAddresses);
        Assert.Equal("retention", attribution.ControlId);
        Assert.Equal(shared, attribution.Source);
        Assert.Empty(TerraformSharedSourceAttribution.FindSharedSources(project, snapshot,
            new[] { a, b, b with { VerifiedSource = null } }));
    }

    [Fact]
    public void CurrentConditionFailureIsNotEquivalentToStaleOrOutOfScopeEvidence()
    {
        var now = DateTimeOffset.UnixEpoch.AddDays(30);
        ProjectScopeKey project = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var waiver = new RiskExceptionRecord
        {
            TenantId = project.TenantId, WorkspaceId = project.WorkspaceId, ProjectId = project.ProjectId,
            FindingId = "finding-A", Status = RiskExceptionStatus.Active,
            CreatedAtUtc = now.AddDays(-1), ExpiresAtUtc = now.AddDays(1),
        };
        var change = new WaiverControlChange(project, "finding-A", "control-A", "v1", "v2");
        var fresh = new WaiverConditionEvidence(project, "finding-A", "control-A", "v2", now.AddMinutes(-1),
            now.AddHours(1), CurrentControlState.ConditionsFailed);
        WaiverRecheckState Evaluate(WaiverConditionEvidence? e) =>
            WaiverControlChangeRecheck.Evaluate(waiver, "control-A", change, e, now);

        Assert.Equal(WaiverRecheckState.VerifiedConditionFailure, Evaluate(fresh));
        Assert.Equal(WaiverRecheckState.ConfirmedConditions, Evaluate(fresh with { State = CurrentControlState.ConditionsStillHold }));
        Assert.Equal(WaiverRecheckState.InsufficientEvidence, Evaluate(fresh with { ValidThrough = now }));
        Assert.Equal(WaiverRecheckState.InsufficientEvidence, Evaluate(fresh with { ControlRevision = "v1" }));
        Assert.Equal(WaiverRecheckState.InsufficientEvidence, Evaluate(fresh with { Project = ProjectScopeKey.Create(project.TenantId, project.WorkspaceId, Guid.NewGuid()) }));
        Assert.Equal(WaiverRecheckState.InsufficientEvidence, Evaluate(null));
        Assert.Equal(WaiverRecheckState.NotApplicable,
            WaiverControlChangeRecheck.Evaluate(waiver, "a-different-control", change, fresh, now));
        Assert.Equal(RiskExceptionStatus.Active, waiver.Status);
    }
}
