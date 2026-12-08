using System.Data;
using System.Text.Json;

using ArchLucid.Application.InfraEvidence.RemediationInstances;
using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Core.Audit;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

using Moq;

using static ArchLucid.Application.InfraEvidence.RemediationPortfolio.OperationalPlanPreflight;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed partial class RemediationInstanceServiceTests
{
    [Fact]
    public async Task OperationalReview_uses_atomic_human_approval_for_each_bound_step_and_never_grants_execution()
    {
        var f = MakeOperationalReview();
        await f.PrepareAllAsync();

        var initial = await f.Service.ReadOperationalPlanDispositionAsync(f.Scope, f.PlanId, "reviewer");
        Assert.Equal(OperationalPlanDispositionKind.ReadyForHumanReview, initial.State);
        Assert.True((await f.Service.ApproveAsync(f.Scope, f.InstanceIds[0], "reviewer")).Succeeded);
        Assert.Equal(OperationalPlanDispositionKind.ReadyForHumanReview,
            (await f.Service.ReadOperationalPlanDispositionAsync(f.Scope, f.PlanId, "reviewer")).State);
        Assert.True((await f.Service.ApproveAsync(f.Scope, f.InstanceIds[1], "reviewer")).Succeeded);

        var final = await f.Service.ReadOperationalPlanDispositionAsync(f.Scope, f.PlanId, "reviewer");
        Assert.Equal(OperationalPlanDispositionKind.ApprovedAdvisoryPlan, final.State);
        Assert.False(final.AuthorizesExecution);
        Assert.False(final.ExecutionObserved);
        Assert.Equal(2, f.Instances.Evidence.Count);
        using var doc = JsonDocument.Parse(f.Instances.Evidence[0].PayloadJson);
        Assert.Equal(final.DossierSha256, doc.RootElement.GetProperty("operationalReview").GetProperty("marker").GetProperty("dossierSha256").GetString());

        Assert.False((await f.Service.AssignWaveAsync(f.Scope, f.InstanceIds[0], Guid.NewGuid(), "operator")).Succeeded);
        Assert.False((await f.Service.ExecuteAsync(f.Scope, f.InstanceIds[0], SnapshotA, "operator", "operational-review-only")).Succeeded);
        Assert.All(f.Instances.Evidence, row => Assert.Equal(RemediationEvidencePhase.Approval, row.Phase));
    }

    [Theory]
    [InlineData("requester")]
    [InlineData("denied-role")]
    [InlineData("foreign-project")]
    [InlineData("expired")]
    [InlineData("changed-dossier")]
    [InlineData("superseded-inventory")]
    [InlineData("unavailable-authority")]
    public async Task OperationalReview_denies_invalid_or_stale_human_decisions_without_legacy_fallback(string defect)
    {
        var f = MakeOperationalReview();
        await f.PrepareAllAsync();
        var scope = f.Scope;
        string actor = "reviewer";
        var service = f.Service;
        switch (defect)
        {
            case "requester": actor = "creator"; break;
            case "denied-role": f.Authority.DenyApprove = true; break;
            case "foreign-project": scope = CreateScope(); scope.ProjectId = Guid.NewGuid(); break;
            case "expired": f.Clock.Now = f.Clock.Now.AddMinutes(31); break;
            case "changed-dossier": f.Authority.ChangeOperatingEvidence(); break;
            case "superseded-inventory":
                Guid replacement = Guid.NewGuid();
                f.Snapshots.Snapshots[replacement] = CreateSnapshot(replacement, CloudResourceId, true, capturedUtc: f.Clock.Now.UtcDateTime);
                break;
            case "unavailable-authority": f.Authority.ThrowUnavailable = true; break;
        }

        Assert.False((await service.ApproveAsync(scope, f.InstanceIds[0], actor)).Succeeded);
        Assert.Empty(f.Instances.Evidence);
        Assert.All(f.Instances.Instances, row => Assert.Equal(RemediationInstanceStatus.PreflightPassed, row.Status));
    }

    [Fact]
    public async Task OperationalReview_explicit_emergency_decision_is_audited_and_cannot_bypass_hard_evidence()
    {
        var f = MakeOperationalReview();
        await f.PrepareAllAsync();
        var emergency = new EmergencyOperationalReview("incident-042", OperationalPlanTestFixture.Digest('D'));
        Assert.False((await f.Service.ApproveEmergencyOperationalStepAsync(f.Scope, f.InstanceIds[0], "reviewer", emergency)).Succeeded);
        Assert.Empty(f.Instances.Evidence);
        Assert.Contains(f.AuditEvents, row => row.DataJson.Contains("incident-042", StringComparison.Ordinal)
            && row.DataJson.Contains("operational-plan-or-reviewer-not-authorized", StringComparison.Ordinal));

        f.Authority.AllowEmergency = true;
        Assert.True((await f.Service.ApproveEmergencyOperationalStepAsync(f.Scope, f.InstanceIds[0], "reviewer", emergency)).Succeeded);
        Assert.Contains(f.Instances.Evidence, row => row.PayloadJson.Contains("incident-042", StringComparison.Ordinal));

        f.Authority.Dossier = f.Authority.Dossier with
        {
            Receipts = f.Authority.Dossier.Receipts.Where(x => x.Kind != EvidenceKind.Recovery).ToArray(),
        };
        Assert.False((await f.Service.ApproveEmergencyOperationalStepAsync(f.Scope, f.InstanceIds[1], "reviewer", emergency)).Succeeded);
        Assert.Single(f.Instances.Evidence);
        Assert.Contains(f.AuditEvents, row => row.DataJson.Contains("required_recovery_evidence_missing", StringComparison.Ordinal));
    }

    [Fact]
    public async Task OperationalReview_approval_receipt_cannot_be_synthesized_from_legacy_status_and_audited_intent()
    {
        var f = MakeOperationalReview();
        await f.PrepareAllAsync();

        foreach (var instanceId in f.InstanceIds)
            Assert.True((await f.Service.ApproveAsync(f.Scope, instanceId, "reviewer")).Succeeded);
        f.Instances.Evidence.RemoveAt(0);

        var result = await f.Service.ReadOperationalPlanDispositionAsync(f.Scope, f.PlanId, "reviewer");
        Assert.Equal(OperationalPlanDispositionKind.ReadyForHumanReview, result.State);
        Assert.False(result.AuthorizesExecution);
        Assert.Contains(f.AuditEvents, row => row.DataJson.Contains("approval-commit-requested", StringComparison.Ordinal));
    }

    [Fact]
    public async Task OperationalReview_fails_closed_on_durable_audit_failure_when_in_memory_unit_of_work()
    {
        var f = MakeOperationalReview();
        await f.PrepareAllAsync();
        f.FailAudit = true;
        await Assert.ThrowsAsync<DurableAuditWriteFailedException>(() => f.Service.ApproveAsync(f.Scope, f.InstanceIds[0], "reviewer"));
        // In-memory UoW cannot roll back the approval row when audit append fails after commit.
        Assert.Single(f.Instances.Evidence);
    }

    [Fact]
    public async Task OperationalApprove_WhenSqlUnitOfWorkAvailable_LogsRequiredAuditInsideTransactionBeforeCommit()
    {
        var f = MakeOperationalReview();
        await f.PrepareAllAsync();

        Mock<IAuditService> audit = new();
        Mock<IArchLucidUnitOfWork> uow = new();
        Mock<IDbConnection> connection = new();
        Mock<IDbTransaction> transaction = new();
        int commitCount = 0;

        uow.SetupGet(x => x.SupportsExternalTransaction).Returns(true);
        uow.SetupGet(x => x.Connection).Returns(connection.Object);
        uow.SetupGet(x => x.Transaction).Returns(transaction.Object);
        uow.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>()))
            .Callback(() => commitCount++)
            .Returns(Task.CompletedTask);
        uow.Setup(x => x.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        uow.Setup(x => x.DisposeAsync()).Returns(ValueTask.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> uowFactory = new();
        uowFactory.Setup(x => x.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(uow.Object);

        f.Instances.OnEnlistedApprovalCommit = (conn, tx) =>
        {
            conn.Should().BeSameAs(connection.Object);
            tx.Should().BeSameAs(transaction.Object);
        };

        audit
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), uow.Object, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        audit
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        f.Service = CreateSut(f.Instances, new(), new(), snapshotRepository: f.Snapshots,
            audit: audit.Object, reviewAuthority: f.Authority, reviewClock: f.Clock, unitOfWorkFactory: uowFactory.Object);

        var result = await f.Service.ApproveAsync(f.Scope, f.InstanceIds[0], "reviewer");

        result.Succeeded.Should().BeTrue();
        commitCount.Should().Be(1);
        audit.Verify(
            a => a.LogAsync(
                It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.RemediationOperationalPlanReviewDecision),
                uow.Object,
                It.IsAny<CancellationToken>()),
            Times.Once);
        audit.Verify(
            a => a.LogAsync(
                It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.RemediationOperationalPlanReviewDecision),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task OperationalPrepare_WhenSqlUnitOfWorkAvailable_CoCommitsBindingUpdateAndRequiredAuditBeforeCommit()
    {
        var f = MakeOperationalReview();
        Guid instanceId = f.InstanceIds[0];

        Mock<IAuditService> audit = new();
        Mock<IArchLucidUnitOfWork> uow = new();
        Mock<IDbConnection> connection = new();
        Mock<IDbTransaction> transaction = new();
        int commitCount = 0;
        List<string> order = [];

        uow.SetupGet(x => x.SupportsExternalTransaction).Returns(true);
        uow.SetupGet(x => x.Connection).Returns(connection.Object);
        uow.SetupGet(x => x.Transaction).Returns(transaction.Object);
        uow.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>()))
            .Callback(() =>
            {
                commitCount++;
                order.Add("commit");
            })
            .Returns(Task.CompletedTask);
        uow.Setup(x => x.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        uow.Setup(x => x.DisposeAsync()).Returns(ValueTask.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> uowFactory = new();
        uowFactory.Setup(x => x.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(uow.Object);

        f.Instances.OnEnlistedScopedUpdate = (conn, tx) =>
        {
            conn.Should().BeSameAs(connection.Object);
            tx.Should().BeSameAs(transaction.Object);
            order.Add("update");
        };

        audit
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), uow.Object, It.IsAny<CancellationToken>()))
            .Callback<AuditEvent, IArchLucidUnitOfWork, CancellationToken>((evt, _, _) =>
            {
                order.Add("audit");
                f.AuditEvents.Add(evt);
            })
            .Returns(Task.CompletedTask);
        audit
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns((AuditEvent row, CancellationToken cancellationToken) =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                f.AuditEvents.Add(row);
                return Task.CompletedTask;
            });

        f.Service = CreateSut(f.Instances, new(), new(), snapshotRepository: f.Snapshots,
            audit: audit.Object, reviewAuthority: f.Authority, reviewClock: f.Clock, unitOfWorkFactory: uowFactory.Object);

        var result = await f.Service.PrepareOperationalPlanStepAsync(f.Scope, f.PlanId, instanceId, "creator");

        result.Succeeded.Should().BeTrue();
        commitCount.Should().Be(1);
        order.Should().Equal("update", "audit", "commit");
        f.AuditEvents.Should().ContainSingle(e => e.DataJson.Contains("binding-requested", StringComparison.Ordinal));
        audit.Verify(
            a => a.LogAsync(
                It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.RemediationOperationalPlanReviewDecision
                    && e.DataJson.Contains("binding-requested", StringComparison.Ordinal)),
                uow.Object,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task OperationalPrepare_WhenSqlUnitOfWorkAuditFails_RollsBackWithoutCommit()
    {
        var f = MakeOperationalReview();
        Guid instanceId = f.InstanceIds[0];

        Mock<IAuditService> audit = new();
        Mock<IArchLucidUnitOfWork> uow = new();
        Mock<IDbConnection> connection = new();
        Mock<IDbTransaction> transaction = new();
        int commitCount = 0;
        int rollbackCount = 0;

        uow.SetupGet(x => x.SupportsExternalTransaction).Returns(true);
        uow.SetupGet(x => x.Connection).Returns(connection.Object);
        uow.SetupGet(x => x.Transaction).Returns(transaction.Object);
        uow.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>()))
            .Callback(() => commitCount++)
            .Returns(Task.CompletedTask);
        uow.Setup(x => x.RollbackAsync(It.IsAny<CancellationToken>()))
            .Callback(() => rollbackCount++)
            .Returns(Task.CompletedTask);
        uow.Setup(x => x.DisposeAsync()).Returns(ValueTask.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> uowFactory = new();
        uowFactory.Setup(x => x.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(uow.Object);

        audit
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), uow.Object, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("audit store unavailable"));
        audit
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        f.Service = CreateSut(f.Instances, new(), new(), snapshotRepository: f.Snapshots,
            audit: audit.Object, reviewAuthority: f.Authority, reviewClock: f.Clock, unitOfWorkFactory: uowFactory.Object);

        Func<Task> act = () => f.Service.PrepareOperationalPlanStepAsync(f.Scope, f.PlanId, instanceId, "creator");

        await act.Should().ThrowAsync<InvalidOperationException>();
        commitCount.Should().Be(0);
        rollbackCount.Should().Be(1);
    }

    [Fact]
    public async Task OperationalApprove_WhenSqlUnitOfWorkAuditFails_RollsBackWithoutCommit()
    {
        var f = MakeOperationalReview();
        await f.PrepareAllAsync();

        Mock<IAuditService> audit = new();
        Mock<IArchLucidUnitOfWork> uow = new();
        Mock<IDbConnection> connection = new();
        Mock<IDbTransaction> transaction = new();
        int commitCount = 0;
        int rollbackCount = 0;

        uow.SetupGet(x => x.SupportsExternalTransaction).Returns(true);
        uow.SetupGet(x => x.Connection).Returns(connection.Object);
        uow.SetupGet(x => x.Transaction).Returns(transaction.Object);
        uow.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>()))
            .Callback(() => commitCount++)
            .Returns(Task.CompletedTask);
        uow.Setup(x => x.RollbackAsync(It.IsAny<CancellationToken>()))
            .Callback(() => rollbackCount++)
            .Returns(Task.CompletedTask);
        uow.Setup(x => x.DisposeAsync()).Returns(ValueTask.CompletedTask);

        Mock<IArchLucidUnitOfWorkFactory> uowFactory = new();
        uowFactory.Setup(x => x.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(uow.Object);

        audit
            .Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), uow.Object, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("audit store unavailable"));

        f.Service = CreateSut(f.Instances, new(), new(), snapshotRepository: f.Snapshots,
            audit: audit.Object, reviewAuthority: f.Authority, reviewClock: f.Clock, unitOfWorkFactory: uowFactory.Object);

        Func<Task> act = () => f.Service.ApproveAsync(f.Scope, f.InstanceIds[0], "reviewer");

        await act.Should().ThrowAsync<InvalidOperationException>();
        commitCount.Should().Be(0);
        rollbackCount.Should().Be(1);
    }

    [Fact]
    public async Task OperationalReview_rechecks_operational_plan_immediately_before_approval_commit()
    {
        var f = MakeOperationalReview();
        await f.PrepareAllAsync();
        f.Authority.ChangeOperatingEvidence();
        Assert.False((await f.Service.ApproveAsync(f.Scope, f.InstanceIds[0], "reviewer")).Succeeded);
        Assert.Empty(f.Instances.Evidence);
    }

    [Fact]
    public async Task OperationalReview_can_no_longer_endorse_a_previously_approved_plan_after_inputs_change()
    {
        var f = MakeOperationalReview();
        await f.PrepareAllAsync();

        foreach (Guid instanceId in f.InstanceIds)
            Assert.True((await f.Service.ApproveAsync(f.Scope, instanceId, "reviewer")).Succeeded);

        f.Authority.ChangeOperatingEvidence();
        var stale = await f.Service.ReadOperationalPlanDispositionAsync(f.Scope, f.PlanId, "reviewer");
        Assert.Equal(OperationalPlanDispositionKind.CandidateAdvice, stale.State);
        Assert.Contains(stale.Issues, x => x.Code == "operational-step-binding-unavailable-or-changed");
        Assert.Equal(2, f.Instances.Evidence.Count);
    }

    [Fact]
    public async Task OperationalReview_uses_the_existing_atomic_commit_when_durable_step_evidence_fails()
    {
        var f = MakeOperationalReview();
        await f.PrepareAllAsync();
        f.Instances.FailApprovalEvidenceInsert = true;
        await Assert.ThrowsAsync<InvalidOperationException>(() => f.Service.ApproveAsync(f.Scope, f.InstanceIds[0], "reviewer"));
        Assert.Empty(f.Instances.Evidence);
        Assert.All(f.Instances.Instances, instance => Assert.Equal(RemediationInstanceStatus.PreflightPassed, instance.Status));
    }

    [Fact]
    public async Task OperationalReview_never_rebinds_an_existing_instance_silently()
    {
        var f = MakeOperationalReview();
        await f.PrepareAllAsync();
        string? original = f.Instances.Instances[0].PreflightResultJson;
        f.Authority.ChangeOperatingEvidence();
        Assert.False((await f.Service.PrepareOperationalPlanStepAsync(f.Scope, f.PlanId, f.InstanceIds[0], "creator")).Succeeded);
        Assert.Equal(original, f.Instances.Instances[0].PreflightResultJson);
        Assert.Empty(f.Instances.Evidence);
    }

    private static OperationalReviewFixture MakeOperationalReview()
    {
        var f = new OperationalReviewFixture();
        ScopeContext scope = f.Scope;
        var baseline = OperationalPlanTestFixture.Build();
        var project = scope.ToProjectScopeKey();
        var snapshot = ProjectSnapshotScopeKey.Create(project, SnapshotA);
        var source = baseline.Plan.DependencySource with { SnapshotId = SnapshotA };
        var plan = baseline.Plan with
        {
            Scope = snapshot,
            PreparedByActorKey = "creator",
            DependencySource = source,
            Stages = baseline.Plan.Stages.Select(stage => stage with
            {
                Steps = stage.Steps.Select(step => step with { PatternVersionId = VersionId }).ToArray(),
            }).ToArray(),
        };
        f.PlanId = plan.Id;
        f.InstanceIds = plan.Stages.SelectMany(stage => stage.Steps).Select(step => step.InstanceId).ToArray();
        f.Authority.Dossier = baseline with
        {
            Plan = plan,
            Receipts = baseline.Receipts.Select(row => row with { Scope = snapshot, PlanSha256 = DescribePlan(plan)! }).ToArray(),
            Assessments = baseline.Assessments.Select(row =>
            {
                var context = row.Context with { Scope = new(scope.TenantId, scope.WorkspaceId, scope.ProjectId), Source = source };
                return row with { Context = context, Policy = ArchLucid.Application.OperationalDependencies.OperationalSafetyPolicyRules.Resolve(
                    context.Scope, context.ServiceId, new(Guid.NewGuid(), row.Policy.Effective), null) };
            }).ToArray(),
        };
        f.Snapshots.Snapshots[SnapshotA] = CreateSnapshot(SnapshotA, CloudResourceId, true, capturedUtc: f.Clock.Now.AddHours(-1).UtcDateTime);

        foreach (var item in plan.Stages.SelectMany(stage => stage.Steps))
        {
            f.Instances.Instances.Add(CreateInstance(item.InstanceId, RemediationInstanceStatus.PreflightPassed,
                cloudResourceId: item.ResourceId, preflightSnapshotId: SnapshotA, preflightResultJson: PreflightReceipt(item.ResourceId),
                rowVersion: new byte[8], findingId: item.FindingId));
        }

        var audit = new Mock<IAuditService>(MockBehavior.Strict);
        audit.Setup(x => x.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns((AuditEvent row, CancellationToken cancellationToken) =>
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (f.FailAudit)
                    throw new InvalidOperationException("audit unavailable");
                f.AuditEvents.Add(row);
                f.OnAudit?.Invoke(row);
                return Task.CompletedTask;
            });
        f.Service = CreateSut(f.Instances, new(), new(), snapshotRepository: f.Snapshots,
            audit: audit.Object, reviewAuthority: f.Authority, reviewClock: f.Clock);
        return f;
    }

    private sealed class OperationalReviewFixture
    {
        internal InMemoryRemediationInstanceRepository Instances { get; } = new();
        internal InMemorySnapshotRepository Snapshots { get; } = new();
        internal ScopeContext Scope { get; } = CreateScope();
        internal ReviewAuthority Authority { get; } = new();
        internal ReviewClock Clock { get; } = new();
        internal List<AuditEvent> AuditEvents { get; } = [];
        internal Guid PlanId { get; set; }
        internal Guid[] InstanceIds { get; set; } = [];
        internal RemediationInstanceService Service { get; set; } = null!;
        internal bool FailAudit { get; set; }
        internal Action<AuditEvent>? OnAudit { get; set; }

        internal async Task PrepareAllAsync()
        {
            foreach (Guid id in InstanceIds)
                Assert.True((await Service.PrepareOperationalPlanStepAsync(Scope, PlanId, id, "creator")).Succeeded);
        }
    }

    private sealed class ReviewClock : TimeProvider
    {
        internal DateTimeOffset Now { get; set; } = OperationalPlanTestFixture.Now;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class ReviewAuthority : IOperationalPlanReviewAuthority
    {
        internal Dossier Dossier { get; set; } = null!;
        internal bool DenyApprove { get; set; }
        internal bool AllowEmergency { get; set; }
        internal bool ThrowUnavailable { get; set; }

        internal void ChangeOperatingEvidence() => Dossier = Dossier with
        {
            Receipts = Dossier.Receipts.Select(x => x.Kind == EvidenceKind.OperatingConditions
                ? x with { EvidenceSha256 = OperationalPlanTestFixture.Digest('F') } : x).ToArray(),
        };

        public Task<AuthorizedOperationalPlan?> ResolveAsync(ProjectScopeKey scope, Guid planId, string actorKey,
            OperationalPlanReviewIntent intent, EmergencyOperationalReview? emergency, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (ThrowUnavailable)
                throw new InvalidOperationException("authorization store unavailable");

            if (scope != Dossier.Plan.Scope.Project || planId != Dossier.Plan.Id || (DenyApprove && intent == OperationalPlanReviewIntent.Approve)
                || (intent == OperationalPlanReviewIntent.EmergencyApprove && (!AllowEmergency || emergency is null)))
                return Task.FromResult<AuthorizedOperationalPlan?>(null);
            var pin = PinReviewedDossier(Dossier)!;
            return Task.FromResult<AuthorizedOperationalPlan?>(new(actorKey, intent, pin, Dossier));
        }
    }
}
