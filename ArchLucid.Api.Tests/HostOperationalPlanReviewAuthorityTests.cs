using System.Security.Claims;

using ArchLucid.Api.Security;
using ArchLucid.Application.Common;
using ArchLucid.Application.InfraEvidence.RemediationInstances;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Tenancy;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

using Moq;

using static ArchLucid.Application.InfraEvidence.RemediationPortfolio.OperationalPlanPreflight;

namespace ArchLucid.Api.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class HostOperationalPlanReviewAuthorityTests
{
    [Theory]
    [InlineData("no-provider")]
    [InlineData("anonymous")]
    [InlineData("actor-mismatch")]
    [InlineData("wrong-project")]
    [InlineData("wrong-tenant")]
    [InlineData("denied-policy")]
    [InlineData("emergency-without-incident")]
    public async Task Operational_plan_review_rejects_untrusted_context_before_loading_plan(string defect)
    {
        var f = new Fixture(defect == "anonymous", defect == "denied-policy");
        if (defect == "wrong-project")
            f.Scope.ProjectId = Guid.NewGuid();
        if (defect == "wrong-tenant")
            f.Scope.TenantId = Guid.NewGuid();
        var sut = f.Make(defect == "no-provider" ? null : f.Source.Object);
        var result = await sut.ResolveAsync(f.Project, f.PlanId,
            defect == "actor-mismatch" ? "forged-reviewer" : "reviewer",
            defect == "emergency-without-incident" ? OperationalPlanReviewIntent.EmergencyApprove : OperationalPlanReviewIntent.Approve,
            null, CancellationToken.None);
        Assert.Null(result);
        f.Source.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Operational_plan_review_requires_host_policy_and_independent_incident_authority()
    {
        var f = new Fixture();
        var emergency = new EmergencyOperationalReview("incident-99", new string('A', 64));
        using CancellationTokenSource cancel = new();
        f.Source.Setup(x => x.ReadForActorAsync(f.Project, f.PlanId, "reviewer",
            OperationalPlanReviewIntent.EmergencyApprove, emergency, cancel.Token)).ReturnsAsync((AuthorizedOperationalPlan?)null);
        var auth = f.Make(f.Source.Object);

        Assert.Null(await auth.ResolveAsync(f.Project, f.PlanId, "reviewer", OperationalPlanReviewIntent.EmergencyApprove,
            emergency, cancel.Token));
        f.Policy.Verify(x => x.AuthorizeAsync(f.Http.HttpContext!.User,
            new EvidenceReadResource(f.Project.TenantId, f.Project.WorkspaceId, f.Project.ProjectId, f.PlanId),
            ArchLucidPolicies.ExecuteAuthority), Times.Once);
        f.Source.Verify(x => x.ReadForActorAsync(f.Project, f.PlanId, "reviewer", OperationalPlanReviewIntent.EmergencyApprove,
            emergency, cancel.Token), Times.Once);
    }

    [Fact]
    public async Task Same_reviewed_dossier_is_rejected_after_tightening_the_current_hard_constraint()
    {
        var f = new Fixture();
        var now = new DateTimeOffset(2026, 12, 3, 12, 0, 0, TimeSpan.Zero);
        var context = new OperationalContinuityContext(
            new(f.Project.TenantId, f.Project.WorkspaceId, f.Project.ProjectId),
            new(OperationalDependencySource.ArchitectureGraph, Guid.NewGuid(), "inventory-revision", now.AddHours(-1).UtcDateTime),
            "orders", "test", now.AddHours(-1), now);
        var revisionA = new VersionedOperationalSafetyPolicy(Guid.NewGuid(), new(MaximumCriticalOutages: 1));
        string stored = OperationalSafetyPolicyCodec.Encode(revisionA);
        var ct = CancellationToken.None;
        f.SettingsRepository.Setup(r => r.ReadOperationalSafetySettingsAsync(
            f.Project.TenantId, It.IsAny<string>(), It.IsAny<string?>(), ct))
            .ReturnsAsync(() => new(stored, null));
        var work = new Mock<IArchLucidUnitOfWork>();
        work.SetupGet(w => w.SupportsExternalTransaction).Returns(true);
        f.Units.Setup(u => u.CreateAsync(ct)).ReturnsAsync(work.Object);
        f.Audit.Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), work.Object, ct)).Returns(Task.CompletedTask);
        f.SettingsRepository.Setup(r => r.TryReplaceOperationalSafetySettingAsync(
            f.Project.TenantId, It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<string>(), work.Object, ct))
            .ReturnsAsync((Guid _, string _, string? expected, string next, IArchLucidUnitOfWork _, CancellationToken _) =>
            {
                Assert.Equal(stored, expected);
                stored = next;
                return true;
            });

        var pinA = await f.Settings.PinAsync(context, ct);
        var snapshot = ProjectSnapshotScopeKey.Create(f.Project, context.Source.SnapshotId);
        var hash = new string('A', 64);
        var stage = new Stage("canary", new(now.AddHours(1), now.AddHours(2)),
            [new("step", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), [])],
            new(hash, "Checks pass", "Checks fail"),
            new(RecoveryKind.Rollback, hash, "Restore baseline", 60));
        var plan = new Plan(f.PlanId, snapshot, context.Environment, "author", context.Source, [context.ServiceId], [stage]);
        string planHash = Assert.IsType<string>(DescribePlan(plan));
        Receipt ReceiptFor(EvidenceKind kind, string? stageId = null) =>
            new(kind, stageId, snapshot, planHash, hash, now.AddMinutes(-5), now.AddMinutes(30), EvidenceState.Established);
        var impact = new OperationalContinuityScenarioResult([],
            [new("orders", "Orders", "Critical", "available", "unavailable", "new-modeled-outage", "synthetic-inventory")],
            1, 1, "one modeled critical outage", "restore orders");
        var dossier = new Dossier(plan,
            [ReceiptFor(EvidenceKind.Dependencies), ReceiptFor(EvidenceKind.ModeledImpact),
                ReceiptFor(EvidenceKind.OwnerConstraints), ReceiptFor(EvidenceKind.OperatingConditions),
                ReceiptFor(EvidenceKind.Checkpoint, stage.Id), ReceiptFor(EvidenceKind.Recovery, stage.Id)],
            [new StageAssessment(stage.Id, context, pinA, impact, true, new())]);
        var authorityPin = Assert.IsType<AuthorityPin>(PinReviewedDossier(dossier));
        Assert.Equal(State.ReadyForHumanReview, Evaluate(authorityPin, dossier, now).State);
        var reviewedA = new AuthorizedOperationalPlan("reviewer", OperationalPlanReviewIntent.Approve, authorityPin, dossier);
        f.Source.Setup(s => s.ReadForActorAsync(f.Project, f.PlanId, "reviewer", reviewedA.Intent, null, ct))
            .ReturnsAsync(reviewedA);

        var host = f.Make(f.Source.Object);
        Assert.Equal(authorityPin, (await host.ResolveAsync(f.Project, f.PlanId, "reviewer", reviewedA.Intent, null, ct))?.Pin);

        var saved = await f.Settings.ReplaceAsync(null, revisionA.Revision.ToString("N"), new(MaximumCriticalOutages: 0),
            "policy-admin", ct);
        Assert.Equal(OperationalSafetySettingsWriteStatus.Saved, saved.Status);
        work.Verify(w => w.CommitAsync(ct), Times.Once);
        var pinB = await f.Settings.PinAsync(context, ct);
        Assert.NotEqual(pinA.Pin, pinB.Pin);
        Assert.Equal(0, pinB.Effective.MaximumCriticalOutages);
        Assert.Null(await host.ResolveAsync(f.Project, f.PlanId, "reviewer", reviewedA.Intent, null, ct));
        var dossierB = dossier with { Assessments = [dossier.Assessments[0] with { Policy = pinB }] };
        var refreshed = Evaluate(Assert.IsType<AuthorityPin>(PinReviewedDossier(dossierB)), dossierB, now);
        Assert.Equal(State.CandidateAdvice, refreshed.State);
        Assert.Contains(refreshed.Issues, x => x.Code == "critical-service-outages_violated");
    }

    private sealed class Fixture
    {
        internal ProjectScopeKey Project { get; } = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        internal Guid PlanId { get; } = Guid.NewGuid();
        internal HttpContextAccessor Http { get; } = new();
        internal ScopeContext Scope { get; }
        internal Mock<IAuthorizationService> Policy { get; } = new(MockBehavior.Strict);
        internal Mock<IReviewedOperationalPlanSource> Source { get; } = new(MockBehavior.Strict);
        internal Mock<ITenantSettingsRepository> SettingsRepository { get; } = new(MockBehavior.Strict);
        internal Mock<IArchLucidUnitOfWorkFactory> Units { get; } = new(MockBehavior.Strict);
        internal Mock<IAuditService> Audit { get; } = new(MockBehavior.Strict);
        internal OperationalSafetyPolicySettings Settings { get; }
        private readonly Mock<IScopeContextProvider> scopes = new(MockBehavior.Strict);
        private readonly Mock<IActorContext> actors = new(MockBehavior.Strict);

        internal Fixture(bool anonymous = false, bool deny = false)
        {
            Scope = new() { TenantId = Project.TenantId, WorkspaceId = Project.WorkspaceId, ProjectId = Project.ProjectId };
            Http.HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "reviewer")], anonymous ? null : "tests")),
            };
            scopes.Setup(x => x.GetCurrentScope()).Returns(Scope);
            actors.Setup(x => x.GetActorId()).Returns("reviewer");
            Settings = new(SettingsRepository.Object, scopes.Object, Units.Object, Audit.Object,
                NullLogger<OperationalSafetyPolicySettings>.Instance);
            Policy.Setup(x => x.AuthorizeAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<object>(), ArchLucidPolicies.ExecuteAuthority))
                .ReturnsAsync(deny ? AuthorizationResult.Failed() : AuthorizationResult.Success());
        }

        internal HostOperationalPlanReviewAuthority Make(IReviewedOperationalPlanSource? source) =>
            new(Http, scopes.Object, actors.Object, Policy.Object, Settings, source);
    }
}
