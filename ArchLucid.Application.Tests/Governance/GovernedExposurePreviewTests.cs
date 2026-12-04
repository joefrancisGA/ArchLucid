using ArchLucid.Application.Governance;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class GovernedExposurePreviewTests
{
    private static readonly ProjectScopeKey Scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 1, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("current", (int)ConditionalRiskAcceptance.Outcome.Covered)]
    [InlineData("foreign", (int)ConditionalRiskAcceptance.Outcome.Unverified)]
    [InlineData("expired-control", (int)ConditionalRiskAcceptance.Outcome.Unverified)]
    [InlineData("different-control", (int)ConditionalRiskAcceptance.Outcome.Unverified)]
    [InlineData("owner-approval", (int)ConditionalRiskAcceptance.Outcome.Unverified)]
    [InlineData("changed-policy", (int)ConditionalRiskAcceptance.Outcome.Reconsider)]
    [InlineData("control-failed", (int)ConditionalRiskAcceptance.Outcome.Reconsider)]
    public void Conditional_waiver_requires_matching_approval_and_fresh_control_without_lowering_severity(
        string scenario, int expected)
    {
        // xUnit does not expose an internal application enum in this public test signature.
        var waiver = new RiskExceptionRecord
        {
            RiskExceptionId = Guid.NewGuid(), TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId,
            ProjectId = Scope.ProjectId, FindingId = "critical-control", OwnerUserId = "owner",
            ExpiresAtUtc = Now.AddHours(12), Status = RiskExceptionStatus.Active, EvidenceRef = "reviewed-evidence",
        };
        var resourceId = Guid.NewGuid();
        var basis = new ConditionalRiskAcceptance.Basis(Scope, waiver.RiskExceptionId, waiver.FindingId,
            scenario == "owner-approval" ? waiver.OwnerUserId : "reviewer", Now.AddHours(-1), waiver.ExpiresAtUtc,
            "policy-1", "control-1", resourceId, "reviewed-evidence", FindingSeverity.Critical);
        var evidence = new ConditionalRiskAcceptance.ControlReceipt(
            scenario == "foreign" ? ProjectScopeKey.Create(Scope.TenantId, Scope.WorkspaceId, Guid.NewGuid()) : Scope,
            scenario == "different-control" ? "control-2" : "control-1", resourceId, Now.AddMinutes(-5),
            scenario == "expired-control" ? Now : Now.AddMinutes(5), Guid.NewGuid(), scenario != "control-failed");
        var decision = ConditionalRiskAcceptance.Evaluate(Scope, waiver, basis, evidence, FindingSeverity.Critical,
            scenario == "changed-policy" ? "policy-2" : "policy-1", Now);

        Assert.Equal((ConditionalRiskAcceptance.Outcome)expected, decision.State);
        Assert.Equal(FindingSeverity.Critical, decision.OriginalSeverity);
        Assert.Equal(FindingSeverity.Critical, basis.OriginalSeverity);
    }

    [Fact]
    public void Clock_only_expiry_reopens_one_finding_without_altering_either_waiver()
    {
        var resourceId = Guid.NewGuid();
        const string policy = "pinned-policy";
        var before = Now.AddTicks(-1);
        var evidence = new ConditionalRiskAcceptance.ControlReceipt(
            Scope, "control", resourceId, Now.AddMinutes(-2), Now.AddHours(3), Guid.NewGuid(), true);
        RiskExceptionRecord Waiver(string finding, DateTimeOffset expiry) => new()
        {
            RiskExceptionId = Guid.NewGuid(), TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId,
            ProjectId = Scope.ProjectId, FindingId = finding, OwnerUserId = "owner", EvidenceRef = "retained",
            CreatedAtUtc = Now.AddDays(-1), ExpiresAtUtc = expiry, Status = RiskExceptionStatus.Active,
        };
        var expiring = Waiver("expiring", Now);
        var unaffected = Waiver("unaffected", Now.AddHours(1));
        var waivers = new[] { expiring, unaffected };
        var original = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(waivers);
        ConditionalRiskAcceptance.Decision Evaluate(RiskExceptionRecord row, DateTimeOffset at) =>
            ConditionalRiskAcceptance.Evaluate(Scope, row, new(
                Scope, row.RiskExceptionId, row.FindingId, "reviewer", Now.AddHours(-2), row.ExpiresAtUtc,
                policy, "control", resourceId, row.EvidenceRef!, FindingSeverity.Critical), evidence,
                FindingSeverity.Critical, policy, at);

        Assert.All(waivers, row => Assert.Equal(ConditionalRiskAcceptance.Outcome.Covered, Evaluate(row, before).State));
        Assert.Equal(expiring.RiskExceptionId, Assert.Single(waivers,
            row => Evaluate(row, Now).State == ConditionalRiskAcceptance.Outcome.ExpiredOrRevoked).RiskExceptionId);
        Assert.Equal("recorded-waiver-no-longer-effective", Evaluate(expiring, Now).Reason);
        Assert.Equal(FindingSeverity.Critical, Evaluate(expiring, Now).OriginalSeverity);
        Assert.Equal(ConditionalRiskAcceptance.Outcome.Covered, Evaluate(unaffected, Now).State);
        Assert.Equal(original, System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(waivers));
    }

    [Fact]
    public void Alert_preview_distinguishes_materiality_duplicate_critical_upgrade_recovery_and_unknown_coverage()
    {
        var policy = new PostureAlertPreview.Policy(Scope, "revision-1", "model-1", 20, 5, TimeSpan.FromHours(1));
        var prior = new PostureAlertPreview.Observation(Scope, "service-a", policy.Revision, policy.ComparableModel,
            Guid.NewGuid(), Now.AddMinutes(-4), true, 23, 3, false);
        var opened = PostureAlertPreview.Evaluate(Scope, policy, prior, null, Now);
        Assert.Equal(PostureAlertPreview.Outcome.WouldNotify, opened.State);
        Assert.False(opened.SendsNotification);

        var episode = new PostureAlertPreview.Episode(Scope, prior.SubjectKey, policy.Revision, prior.EvidenceId,
            prior.ObservedUtc, true, false);
        Assert.Equal(PostureAlertPreview.Outcome.SuppressDuplicate, PostureAlertPreview.Evaluate(Scope, policy, prior, episode, Now).State);
        var latest = prior with { EvidenceId = Guid.NewGuid(), ObservedUtc = Now.AddMinutes(-1) };
        Assert.Equal(PostureAlertPreview.Outcome.SuppressDuplicate, PostureAlertPreview.Evaluate(Scope, policy, latest, episode, Now).State);
        var critical = PostureAlertPreview.Evaluate(Scope, policy,
            latest with { CoverageComplete = false, ConfirmedCritical = true }, episode, Now);
        Assert.Equal(PostureAlertPreview.Outcome.WouldNotify, critical.State);
        Assert.False(critical.SendsNotification);

        var recovered = latest with { AbsoluteExposure = 10, BaselineDelta = 0 };
        Assert.Equal(PostureAlertPreview.Outcome.WouldRecover, PostureAlertPreview.Evaluate(Scope, policy, recovered, episode, Now).State);
        Assert.Equal(PostureAlertPreview.Outcome.Unknown, PostureAlertPreview.Evaluate(Scope, policy,
            recovered with { CoverageComplete = false }, episode, Now).State);
        Assert.Equal(PostureAlertPreview.Outcome.Unknown, PostureAlertPreview.Evaluate(Scope, policy,
            recovered with { ComparableModel = "model-2" }, episode, Now).State);
    }
}
