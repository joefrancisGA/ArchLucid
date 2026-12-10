using System.Data;
using System.Text.Json;
using System.Text.Json.Nodes;

using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.InfraEvidence.OperationalImpact;
using ArchLucid.Application.InfraEvidence.RemediationInstances;
using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.Audit;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Queries;

using FluentAssertions;

using Microsoft.Extensions.Time.Testing;

using Moq;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed partial class RemediationInstanceServiceTests
{
    private static readonly Guid TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid WorkspaceId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid ProjectId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid FindingId = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly Guid PatternId = Guid.Parse("55555555-5555-5555-5555-555555555555");
    private static readonly Guid VersionId = Guid.Parse("66666666-6666-6666-6666-666666666666");
    private static readonly Guid SnapshotA = Guid.Parse("77777777-7777-7777-7777-777777777777");
    private static readonly Guid SnapshotB = Guid.Parse("88888888-8888-8888-8888-888888888888");
    private static readonly Guid CloudResourceId = Guid.Parse("99999999-9999-9999-9999-999999999999");

    [Fact]
    public async Task CreateFromMatch_rejects_non_approved_pattern()
    {
        InMemoryRemediationInstanceRepository instanceRepository = new();
        InMemoryRemediationPatternMatchRepository matchRepository = new();
        matchRepository.ActiveMatch = CreateMatch(RemediationPatternMatchKind.ExactMatch);

        InMemoryRemediationPatternRepository patternRepository = new();
        patternRepository.Versions.Add(CreateVersion(RemediationPatternStatus.Draft));

        RemediationInstanceService sut = CreateSut(instanceRepository, matchRepository, patternRepository);

        RemediationInstanceOperationResult result =
            await sut.CreateFromMatchAsync(CreateScope(), FindingId, "creator");

        result.Succeeded.Should().BeFalse();
        result.Blockers.Should().ContainSingle(blocker => blocker.Contains("Approved"));
    }

    [Fact]
    public async Task CreateFromMatch_blocks_conflict_match()
    {
        InMemoryRemediationInstanceRepository instanceRepository = new();
        InMemoryRemediationPatternMatchRepository matchRepository = new();
        matchRepository.ActiveMatch = CreateMatch(RemediationPatternMatchKind.Conflict);

        RemediationInstanceService sut = CreateSut(
            instanceRepository,
            matchRepository,
            new InMemoryRemediationPatternRepository());

        RemediationInstanceOperationResult result =
            await sut.CreateFromMatchAsync(CreateScope(), FindingId, "creator");

        result.Succeeded.Should().BeFalse();
        result.Blockers.Should().ContainSingle(blocker => blocker.Contains("conflict", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Preflight_blocks_when_the_snapshot_is_missing_the_target_resource()
    {
        RemediationInstancePreflightResult result = RemediationInstancePreflightEvaluator.Evaluate(
            CreateScope(),
            CreateInstance(Guid.NewGuid(), RemediationInstanceStatus.Classified, cloudResourceId: CloudResourceId),
            CreateVersion(RemediationPatternStatus.Approved),
            CreateMatch(RemediationPatternMatchKind.ExactMatch),
            hasActiveException: true,
            CreateSnapshot(SnapshotA, Guid.NewGuid(), present: false));

        result.Passed.Should().BeFalse();
        result.Blockers.Should().ContainSingle(blocker => blocker.Contains("Target cloud resource"));
    }

    [Fact]
    public async Task High_impact_advisory_is_saved_but_cannot_be_approved_without_rollback()
    {
        ScopeContext scope = CreateScope();
        InMemoryRemediationInstanceRepository instances = new();
        InMemoryRemediationPatternMatchRepository matches = new()
        {
            ActiveMatch = CreateMatch(RemediationPatternMatchKind.ExactMatch),
        };
        InMemoryRemediationPatternRepository patterns = new();
        patterns.Versions.Add(CreateVersion(RemediationPatternStatus.Approved, RemediationAutomationLevel.SemiAutomated,
            new RemediationPatternVersionContent
            {
                ControlObjective = "Restrict public access to a high-impact resource",
                Execution = new RemediationPatternExecutionDefinition
                {
                    RunbookRef = "forward-runbook",
                    VerificationQueries = ["property:enablePublicNetworkAccess=false"],
                },
                Rollback = null,
            }));
        InMemorySnapshotRepository snapshots = new();
        snapshots.Snapshots[SnapshotA] = CreateSnapshot(SnapshotA, Guid.NewGuid(), present: true);
        Mock<IOperationalSecurityFindingRepository> findings = new();
        findings.Setup(r => r.TryGetByIdInScopeAsync(scope.ToProjectScopeKey(), FindingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateOperationalFinding(pathId: null));
        Mock<IOperationalSecurityExceptionRepository> exceptions = new(MockBehavior.Strict);
        exceptions.Setup(r => r.HasActiveExceptionForFindingInScopeAsync(
            scope.ToProjectScopeKey(), FindingId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        Mock<IAdvisoryTerraformRepresentationService> advisory = new(MockBehavior.Strict);
        RemediationInstanceService sut = CreateSut(instances, matches, patterns,
            exceptionRepository: exceptions.Object,
            snapshotRepository: snapshots, findingRepository: findings.Object, advisory: advisory.Object);

        RemediationInstanceOperationResult saved = await sut.CreateFromMatchAsync(scope, FindingId, "creator");
        saved.Succeeded.Should().BeTrue();
        saved.Status.Should().Be(RemediationInstanceStatus.Classified);
        Guid instanceId = saved.InstanceId!.Value;
        RemediationInstanceOperationResult preflight = await sut.RunPreflightAsync(scope, instanceId, SnapshotA, "operator");
        preflight.Succeeded.Should().BeFalse();
        preflight.Blockers.Should().ContainSingle().Which.Should().Contain("Rollback definition is required");
        (await sut.ApproveAsync(scope, instanceId, "approver")).ErrorMessage
            .Should().Be("Only preflight-passed instances may be approved.");
        (await sut.AssignWaveAsync(scope, instanceId, Guid.NewGuid(), "operator")).ErrorMessage
            .Should().Be("Only approved instances may be assigned to a wave.");
        (await sut.ExecuteAsync(scope, instanceId, SnapshotA, "operator", "blocked-rollback")).ErrorMessage
            .Should().Be("Only wave-assigned instances may be executed.");

        RemediationInstanceRecord stored = instances.Instances.Should().ContainSingle().Which;
        stored.Status.Should().Be(RemediationInstanceStatus.PreflightBlocked);
        stored.PreflightResultJson.Should().Contain("Rollback definition is required");
        stored.ApprovedUtc.Should().BeNull();
        stored.ExecutionSnapshotId.Should().BeNull();
        instances.Evidence.Should().BeEmpty();
        advisory.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Execute_does_not_set_verified_status()
    {
        InMemoryRemediationInstanceRepository instanceRepository = new();
        Guid instanceId = Guid.NewGuid();
        instanceRepository.Instances.Add(CreateApprovalReadyInstance(instanceId));

        InMemoryRemediationPatternMatchRepository matchRepository = new();
        matchRepository.ActiveMatch = CreateMatch(RemediationPatternMatchKind.ExactMatch);

        InMemoryRemediationPatternRepository patternRepository = new();
        patternRepository.Versions.Add(CreateVersion(RemediationPatternStatus.Approved, RemediationAutomationLevel.Guided));

        InMemorySnapshotRepository snapshotRepository = new();
        snapshotRepository.Snapshots[SnapshotA] = CreateSnapshot(SnapshotA, CloudResourceId, present: true);

        RemediationInstanceService sut = CreateSut(
            instanceRepository,
            matchRepository,
            patternRepository,
            exceptionRepository: new InMemoryOperationalSecurityExceptionRepository { HasActiveException = true },
            snapshotRepository: snapshotRepository);

        await ApproveAndAssignAsync(sut, CreateScope(), instanceId);
        RemediationInstanceOperationResult result = await sut.ExecuteAsync(
            CreateScope(),
            instanceId,
            SnapshotA,
            "executor",
            "corr-1");

        result.Succeeded.Should().BeTrue();
        result.Status.Should().Be(RemediationInstanceStatus.Executed);
        result.Status.Should().NotBe(RemediationInstanceStatus.Verified);

        instanceRepository.Instances.Single().Status.Should().Be(RemediationInstanceStatus.Executed);
        instanceRepository.Evidence.Should().Contain(evidence => evidence.Phase == RemediationEvidencePhase.ExecuteResult);
    }

    [Theory]
    [InlineData("snapshot-out-of-scope")]
    [InlineData("finding-run-denied")]
    [InlineData("snapshot-run-denied")]
    public async Task Execute_denies_unreadable_evidence_before_any_manifest_or_write(string failure)
    {
        Guid instanceId = Guid.NewGuid(), assessmentId = Guid.NewGuid();
        Guid findingRun = Guid.NewGuid(), snapshotRun = Guid.NewGuid();
        ScopeContext scope = CreateScope();
        InMemoryRemediationInstanceRepository instances = new();
        instances.Instances.Add(CreateInstance(instanceId, RemediationInstanceStatus.WaveAssigned));
        InMemorySnapshotRepository snapshots = new();
        if (failure != "snapshot-out-of-scope")
            snapshots.Snapshots[SnapshotA] = CreateSnapshot(SnapshotA, CloudResourceId, present: true);

        Mock<IProjectScopedOperationalSecurityFindingRepository> findings = new(MockBehavior.Strict);
        findings.Setup(r => r.TryGetByIdInScopeAsync(scope.ToProjectScopeKey(), FindingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OperationalSecurityFindingRecord { FindingId = FindingId, AssessmentId = assessmentId });
        Mock<IAuditManualEvidenceRepository> links = new(MockBehavior.Strict);
        links.Setup(r => r.ListArchitectureLinksByAssessmentInScopeAsync(scope.ToProjectScopeKey(), assessmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new AuditArchitectureEvidenceLinkRecord { RunId = findingRun }]);
        Mock<IArchitectureDiagramReconciliationRepository> reconciliation = new(MockBehavior.Strict);
        reconciliation.Setup(r => r.ListRunIdsBySnapshotAsync(TenantId, SnapshotA, It.IsAny<CancellationToken>()))
            .ReturnsAsync([snapshotRun]);
        Mock<IInfraEvidenceRunReadAccess> access = new(MockBehavior.Strict);
        access.Setup(r => r.CanReadRunAsync(It.Is<ScopeContext>(s =>
                s.TenantId == TenantId && s.WorkspaceId == WorkspaceId && s.ProjectId == ProjectId),
                findingRun, It.IsAny<CancellationToken>()))
            .ReturnsAsync(failure != "finding-run-denied");
        access.Setup(r => r.CanReadRunAsync(It.Is<ScopeContext>(s =>
                s.TenantId == TenantId && s.WorkspaceId == WorkspaceId && s.ProjectId == ProjectId),
                snapshotRun, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        Mock<IAuthorityQueryService> authority = new(MockBehavior.Strict);
        Mock<IAdvisoryTerraformRepresentationService> advisory = new(MockBehavior.Strict);
        Mock<IAuditService> audit = new(MockBehavior.Strict);

        RemediationInstanceService sut = CreateSut(instances, new(), new(),
            snapshotRepository: snapshots, scopedFindingRepository: findings.Object, auditLinks: links.Object,
            authority: authority.Object, reconciliation: reconciliation.Object, runReadAccess: access.Object,
            advisory: advisory.Object, audit: audit.Object);

        RemediationInstanceOperationResult result = await sut.ExecuteAsync(scope, instanceId, SnapshotA, "executor", "corr-1");

        result.Succeeded.Should().BeFalse();
        result.ErrorMessage.Should().Be("Execution evidence is not available in the current scope.");
        result.Blockers.Should().BeEmpty("execution denial is an error, not a preflight blocker");
        instances.Evidence.Should().BeEmpty();
        instances.Instances.Single().Status.Should().Be(RemediationInstanceStatus.WaveAssigned);
        instances.Instances.Single().ExecutionSnapshotId.Should().BeNull();
        authority.VerifyNoOtherCalls();
        advisory.VerifyNoOtherCalls();
        audit.VerifyNoOtherCalls();

        if (failure == "snapshot-out-of-scope")
        {
            findings.VerifyNoOtherCalls();
            links.VerifyNoOtherCalls();
            reconciliation.VerifyNoOtherCalls();
            access.VerifyNoOtherCalls();
        }
        else
        {
            access.Verify(r => r.CanReadRunAsync(It.IsAny<ScopeContext>(), findingRun, It.IsAny<CancellationToken>()), Times.Once);
            access.Verify(r => r.CanReadRunAsync(It.IsAny<ScopeContext>(), snapshotRun, It.IsAny<CancellationToken>()),
                failure == "snapshot-run-denied" ? Times.Once() : Times.Never());
            access.VerifyNoOtherCalls();
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Execute_automated_mode_only_records_the_outcome_of_a_successful_advisory(bool advisorySucceeded)
    {
        Guid instanceId = Guid.NewGuid();
        ScopeContext scope = CreateScope();
        InMemoryRemediationInstanceRepository instances = new();
        instances.Instances.Add(CreateApprovalReadyInstance(instanceId, RemediationAutomationLevel.Automated));
        InMemorySnapshotRepository snapshots = new();
        snapshots.Snapshots[SnapshotA] = CreateSnapshot(SnapshotA, CloudResourceId, present: true);
        InMemoryRemediationPatternRepository patterns = new();
        patterns.Versions.Add(CreateVersion(RemediationPatternStatus.Approved, RemediationAutomationLevel.Automated));

        Mock<IAdvisoryTerraformRepresentationService> advisory = new(MockBehavior.Strict);
        advisory.Setup(r => r.TryBuildFromSnapshotAsync(scope, SnapshotA, false, It.IsAny<CancellationToken>()))
            .Callback(() => instances.Evidence.Should().ContainSingle(e => e.Phase == RemediationEvidencePhase.Approval))
            .ReturnsAsync(new AdvisoryTerraformRepresentationResult { Succeeded = advisorySucceeded });

        RemediationInstanceService sut = CreateSut(instances, new(), patterns, snapshotRepository: snapshots,
            advisory: advisory.Object);
        await ApproveAndAssignAsync(sut, scope, instanceId);
        RemediationInstanceOperationResult result = await sut.ExecuteAsync(scope, instanceId, SnapshotA, "executor", "corr-1");

        result.Succeeded.Should().Be(advisorySucceeded);
        instances.Instances.Single().Status.Should().Be(
            advisorySucceeded ? RemediationInstanceStatus.Executed : RemediationInstanceStatus.WaveAssigned);
        if (advisorySucceeded)
        {
            RemediationEvidenceRecord outcome = instances.Evidence.Single(e => e.Phase == RemediationEvidencePhase.ExecuteResult);
            using JsonDocument payload = JsonDocument.Parse(outcome.PayloadJson);
            payload.RootElement.GetProperty("advisoryOnly").GetBoolean().Should().BeTrue();
        }
        else
        {
            instances.Evidence.Should().ContainSingle().Which.Phase.Should().Be(RemediationEvidencePhase.Approval);
        }
        advisory.Verify(r => r.TryBuildFromSnapshotAsync(scope, SnapshotA, false, It.IsAny<CancellationToken>()), Times.Once);
        advisory.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("unapproved")]
    [InlineData("different-snapshot")]
    [InlineData("superseded")]
    public async Task Execute_rejects_unapproved_or_stale_capture_before_advisory_or_execution_evidence(string defect)
    {
        Guid id = Guid.NewGuid();
        Guid otherSnapshot = Guid.NewGuid();
        ScopeContext scope = CreateScope();
        InMemoryRemediationInstanceRepository instances = new();
        instances.Instances.Add(CreateApprovalReadyInstance(id, RemediationAutomationLevel.Automated));
        InMemorySnapshotRepository snapshots = new();
        snapshots.Snapshots[SnapshotA] = CreateSnapshot(SnapshotA, CloudResourceId, present: true, capturedUtc: DateTime.UnixEpoch);
        snapshots.Snapshots[otherSnapshot] = CreateSnapshot(otherSnapshot, CloudResourceId, present: true,
            capturedUtc: DateTime.UnixEpoch.AddHours(1));
        Mock<IAdvisoryTerraformRepresentationService> advisory = new(MockBehavior.Strict);
        RemediationInstanceService sut = CreateSut(instances, new(), new(), snapshotRepository: snapshots, advisory: advisory.Object);
        await ApproveAndAssignAsync(sut, scope, id);
        if (defect == "unapproved")
            instances.Evidence.Clear();

        RemediationInstanceOperationResult result = await sut.ExecuteAsync(scope, id,
            defect == "different-snapshot" ? otherSnapshot : SnapshotA, "executor", "corr-stale");

        result.Succeeded.Should().BeFalse();
        result.ErrorMessage.Should().Contain("original approved preflight");
        instances.Instances.Single().Status.Should().Be(RemediationInstanceStatus.WaveAssigned);
        instances.Evidence.Should().OnlyContain(e => e.Phase == RemediationEvidencePhase.Approval);
        advisory.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Execute_does_not_reuse_approval_after_same_arm_path_vm_replacement()
    {
        Guid instanceId = Guid.NewGuid();
        ScopeContext scope = CreateScope();
        InMemoryRemediationInstanceRepository instances = new();
        instances.Instances.Add(CreateInstance(instanceId, RemediationInstanceStatus.Classified,
            cloudResourceId: CloudResourceId, rowVersion: new byte[8],
            automationLevel: RemediationAutomationLevel.Automated));
        InMemoryRemediationPatternMatchRepository matches = new()
        {
            ActiveMatch = CreateMatch(RemediationPatternMatchKind.ExactMatch),
        };
        InMemoryRemediationPatternRepository patterns = new();
        patterns.Versions.Add(CreateVersion(RemediationPatternStatus.Approved, RemediationAutomationLevel.Automated));
        var original = CreateSnapshot(SnapshotA, Guid.NewGuid(), present: true, capturedUtc: DateTime.UnixEpoch,
            vmId: Guid.NewGuid());
        var replacement = CreateSnapshot(SnapshotB, Guid.NewGuid(), present: true,
            capturedUtc: DateTime.UnixEpoch.AddHours(1), vmId: Guid.NewGuid());
        replacement.Resources.Single().AzureResourceId.Should().Be(original.Resources.Single().AzureResourceId);
        replacement.Resources.Single().CloudResourceId.Should().Be(original.Resources.Single().CloudResourceId);
        AzureInventoryChangeRecord change = AzureInventoryDiffComparer
            .Compare(original, replacement, SnapshotA, SnapshotB).Should().ContainSingle().Which;
        change.ChangeType.Should().Be(AzureInventoryChangeType.ResourceModified);
        change.CloudResourceId.Should().Be(CloudResourceId);
        change.Property.Should().Be("vmId");
        change.OldValue.Should().Be(original.Properties.Single().PropertyValue);
        change.NewValue.Should().Be(replacement.Properties.Single().PropertyValue);
        change.NewValue.Should().NotBe(change.OldValue);

        InMemorySnapshotRepository snapshots = new();
        snapshots.Snapshots[SnapshotA] = original;
        Mock<IAdvisoryTerraformRepresentationService> advisory = new(MockBehavior.Strict);
        Mock<IOperationalSecurityExceptionRepository> exceptions = new(MockBehavior.Strict);
        exceptions.Setup(r => r.HasActiveExceptionForFindingInScopeAsync(
            scope.ToProjectScopeKey(), FindingId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        RemediationInstanceService sut = CreateSut(instances, matches, patterns,
            exceptionRepository: exceptions.Object, snapshotRepository: snapshots, advisory: advisory.Object);

        RemediationInstanceOperationResult preflight = await sut.RunPreflightAsync(scope, instanceId, SnapshotA, "operator");
        preflight.Succeeded.Should().BeTrue("preflight must pass before testing approval reuse (error: {0}, blockers: {1})",
            preflight.ErrorMessage, string.Join(", ", preflight.Blockers));
        await ApproveAndAssignAsync(sut, scope, instanceId);
        RemediationEvidenceRecord approval = instances.Evidence.Should().ContainSingle().Which;
        approval.Phase.Should().Be(RemediationEvidencePhase.Approval);

        snapshots.Snapshots[SnapshotB] = replacement;

        // A replacement capture is not approved, and the original capture is no longer current.
        foreach (Guid requestedSnapshot in new[] { SnapshotB, SnapshotA })
        {
            RemediationInstanceOperationResult result = await sut.ExecuteAsync(
                scope, instanceId, requestedSnapshot, "executor", $"replacement-{requestedSnapshot:N}");

            result.Succeeded.Should().BeFalse();
            result.ErrorMessage.Should().Contain("original approved preflight");
            RemediationInstanceRecord stored = instances.Instances.Should().ContainSingle().Which;
            stored.Status.Should().Be(RemediationInstanceStatus.WaveAssigned);
            stored.PreflightSnapshotId.Should().Be(SnapshotA);
            stored.ExecutionSnapshotId.Should().BeNull();
            instances.Evidence.Should().ContainSingle().Which.Should().BeSameAs(approval);
            advisory.VerifyNoOtherCalls();
        }
    }

    [Fact]
    public async Task Execute_with_a_retargeted_instance_preserves_the_original_approval_without_readiness()
    {
        Guid id = Guid.NewGuid(), newTarget = Guid.NewGuid();
        ScopeContext scope = CreateScope();
        InMemoryRemediationInstanceRepository instances = new();
        var detail = CreateSnapshot(SnapshotA, CloudResourceId, present: true);
        var recorded = RemediationInstancePreflightEvaluator.Evaluate(scope,
            CreateInstance(id, RemediationInstanceStatus.Classified, cloudResourceId: CloudResourceId),
            CreateVersion(RemediationPatternStatus.Approved), CreateMatch(RemediationPatternMatchKind.ExactMatch),
            hasActiveException: true, detail);
        recorded.Passed.Should().BeTrue();
        string receipt = recorded.ResultJson;
        instances.Instances.Add(CreateInstance(id, RemediationInstanceStatus.PreflightPassed,
            preflightSnapshotId: SnapshotA, preflightResultJson: receipt,
            cloudResourceId: CloudResourceId, rowVersion: new byte[8]));
        InMemorySnapshotRepository snapshots = new();
        snapshots.Snapshots[SnapshotA] = detail;
        Mock<IAdvisoryTerraformRepresentationService> advisory = new(MockBehavior.Strict);
        RemediationInstanceService sut = CreateSut(instances, new(), new(),
            snapshotRepository: snapshots, advisory: advisory.Object);
        await ApproveAndAssignAsync(sut, scope, id);
        RemediationEvidenceRecord approval = instances.Evidence.Should().ContainSingle().Which;

        // Simulate an inconsistent read without giving the product a retarget mutation.
        JsonObject stored = JsonSerializer.SerializeToNode(instances.Instances.Single())!.AsObject();
        stored[nameof(RemediationInstanceRecord.CloudResourceId)] = JsonValue.Create(newTarget);
        instances.Instances[0] = stored.Deserialize<RemediationInstanceRecord>()!;
        var outcome = await sut.ExecuteAsync(scope, id, SnapshotA, "executor", "retargeted");

        outcome.Succeeded.Should().BeFalse();
        outcome.ErrorMessage.Should().Contain("original approved preflight");
        instances.Instances.Single().PreflightResultJson.Should().Be(receipt);
        instances.Instances.Single().Status.Should().Be(RemediationInstanceStatus.WaveAssigned);
        instances.Evidence.Should().ContainSingle().Which.Should().BeSameAs(approval);
        advisory.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Approval_is_blocked_when_second_order_workbench_advisory_blocks()
    {
        Guid id = Guid.NewGuid();
        InMemoryRemediationInstanceRepository instances = new();
        string receipt = PreflightReceipt(CloudResourceId);
        instances.Instances.Add(CreateInstance(id, RemediationInstanceStatus.PreflightPassed,
            preflightSnapshotId: SnapshotA, preflightResultJson: receipt,
            cloudResourceId: CloudResourceId, rowVersion: new byte[8]));

        ScopeContext scope = CreateScope();
        ProjectScopeKey projectScope = scope.ToProjectScopeKey();
        ProjectSnapshotScopeKey snapshotScope = ProjectSnapshotScopeKey.Create(projectScope, SnapshotA);
        OperationalDependencyNode[] nodes =
        [
            new("shared-power", OperationalAvailability.Available, false, []),
            new("replica-a", OperationalAvailability.Available, false, [["shared-power"]]),
            new("replica-b", OperationalAvailability.Available, false, [["shared-power"]]),
            new("checkout", OperationalAvailability.Available, true, [["replica-a", "replica-b"]]),
            new("shipping", OperationalAvailability.Available, true, [["replica-b", "replica-a"]]),
        ];
        ReviewedSecondOrderPlanningInput planning = new(
            DateTimeOffset.UtcNow.AddMinutes(10),
            new RemediationPortfolioSecondOrderReview(
                snapshotScope,
                new OperationalScenario(nodes, [], TopologyComplete: true),
                new OperationalScenario(nodes, [], TopologyComplete: true),
                new OperationalSafetyPolicy(["checkout", "shipping"], MaxCriticalOutages: 0, Preflight: true, Rollback: true, Approval: true),
                [new OperationalDependencyContingency(["shared-power"])]));
        RemediationSecondOrderWorkbenchAdvisory advisory = new(
            new BlockingSecondOrderPlanningSource(projectScope, planning),
            new FakeTimeProvider(DateTimeOffset.UtcNow));
        RemediationInstanceService sut = CreateSut(instances, new(), new(), secondOrderWorkbenchAdvisory: advisory);

        RemediationInstanceOperationResult outcome = await sut.ApproveAsync(scope, id, "approver");

        outcome.Succeeded.Should().BeFalse();
        outcome.ErrorMessage.Should().Contain("second-order operational risk");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Approval_needs_a_receipt_bound_to_its_target(bool legacy)
    {
        Guid id = Guid.NewGuid();
        InMemoryRemediationInstanceRepository instances = new();
        string priorReceipt = legacy ? "{\"passed\":true}" : PreflightReceipt(Guid.NewGuid());
        instances.Instances.Add(CreateInstance(id, RemediationInstanceStatus.PreflightPassed,
            preflightSnapshotId: SnapshotA, preflightResultJson: priorReceipt,
            cloudResourceId: CloudResourceId, rowVersion: new byte[8]));

        var outcome = await CreateSut(instances, new(), new()).ApproveAsync(CreateScope(), id, "approver");

        outcome.Succeeded.Should().BeFalse();
        outcome.ErrorMessage.Should().Contain("fresh, target-bound preflight");
        instances.Instances.Single().PreflightResultJson.Should().Be(priorReceipt);
        instances.Evidence.Should().BeEmpty();
    }

    [Fact]
    public async Task Approval_succeeds_when_both_expectedTarget_and_receipt_targetCloudResourceId_are_null()
    {
        Guid id = Guid.NewGuid();
        InMemoryRemediationInstanceRepository instances = new();
        string priorReceipt = PreflightReceipt(target: null);

        // expectedTarget is null (instance has no cloudResourceId), and receipt targetCloudResourceId is explicitly null
        instances.Instances.Add(CreateInstance(id, RemediationInstanceStatus.PreflightPassed,
            preflightSnapshotId: SnapshotA,
            preflightResultJson: priorReceipt,
            cloudResourceId: null,
            rowVersion: new byte[8]));

        var outcome = await CreateSut(instances, new(), new()).ApproveAsync(CreateScope(), id, "approver");

        outcome.Succeeded.Should().BeTrue();
        instances.Instances.Single().PreflightResultJson.Should().Be(priorReceipt);
    }

    [Theory]
    [InlineData("null")]                 // valid JSON but not an object
    [InlineData("[]")]                   // valid JSON but not an object
    [InlineData("\"text\"")]             // valid JSON but not an object
    [InlineData("{")]                    // invalid JSON
    [InlineData("{}")]                   // missing "passed"
    [InlineData("{\"passed\":\"true\"}")]// non-boolean "passed"
    [InlineData("{\"passed\":1}")]       // non-boolean "passed"
    public async Task Approval_fails_closed_on_malformed_or_invalid_preflight_receipt_json(string priorReceipt)
    {
        Guid id = Guid.NewGuid();
        InMemoryRemediationInstanceRepository instances = new();

        instances.Instances.Add(CreateInstance(id, RemediationInstanceStatus.PreflightPassed,
            preflightSnapshotId: SnapshotA,
            preflightResultJson: priorReceipt,
            cloudResourceId: CloudResourceId,
            rowVersion: new byte[8]));

        var outcome = await CreateSut(instances, new(), new()).ApproveAsync(CreateScope(), id, "approver");

        outcome.Succeeded.Should().BeFalse();
        outcome.ErrorMessage.Should().Contain("fresh, target-bound preflight");
        instances.Instances.Single().PreflightResultJson.Should().Be(priorReceipt);
        instances.Evidence.Should().BeEmpty();
    }

    [Fact]
    public async Task Approval_fails_closed_when_preflight_receipt_passed_is_false_even_if_target_matches()
    {
        Guid id = Guid.NewGuid();
        InMemoryRemediationInstanceRepository instances = new();
        string priorReceipt = PreflightReceipt(passed: false, target: CloudResourceId);

        instances.Instances.Add(CreateInstance(id, RemediationInstanceStatus.PreflightPassed,
            preflightSnapshotId: SnapshotA,
            preflightResultJson: priorReceipt,
            cloudResourceId: CloudResourceId,
            rowVersion: new byte[8]));

        var outcome = await CreateSut(instances, new(), new()).ApproveAsync(CreateScope(), id, "approver");

        outcome.Succeeded.Should().BeFalse();
        outcome.ErrorMessage.Should().Contain("fresh, target-bound preflight");
        instances.Instances.Single().PreflightResultJson.Should().Be(priorReceipt);
        instances.Evidence.Should().BeEmpty();
    }

    private static string PreflightReceipt(Guid? target = null) =>
        JsonSerializer.Serialize(new { passed = true, targetCloudResourceId = target });

    private static string PreflightReceipt(bool passed, Guid? target = null) =>
        JsonSerializer.Serialize(new { passed, targetCloudResourceId = target });

    private static RemediationInstanceRecord CreateApprovalReadyInstance(
        Guid id, RemediationAutomationLevel mode = RemediationAutomationLevel.Guided) =>
        CreateInstance(id, RemediationInstanceStatus.PreflightPassed, preflightSnapshotId: SnapshotA,
            preflightResultJson: PreflightReceipt(), rowVersion: new byte[8], automationLevel: mode);

    private static async Task ApproveAndAssignAsync(RemediationInstanceService sut, ScopeContext scope, Guid id)
    {
        (await sut.ApproveAsync(scope, id, "approver")).Succeeded.Should().BeTrue();
        (await sut.AssignWaveAsync(scope, id, Guid.NewGuid(), "operator")).Succeeded.Should().BeTrue();
    }

    [Fact]
    public async Task AttestChangeImplemented_succeeds_from_executed_and_records_timestamp()
    {
        InMemoryRemediationInstanceRepository instanceRepository = new();
        Guid instanceId = Guid.NewGuid();
        instanceRepository.Instances.Add(CreateInstance(instanceId, RemediationInstanceStatus.Executed));

        RemediationInstanceService sut = CreateSut(
            instanceRepository,
            new InMemoryRemediationPatternMatchRepository(),
            new InMemoryRemediationPatternRepository());

        RemediationInstanceOperationResult result = await sut.AttestChangeImplementedAsync(
            CreateScope(),
            instanceId,
            "attestor");

        result.Succeeded.Should().BeTrue();
        result.Status.Should().Be(RemediationInstanceStatus.ChangeImplemented);
        instanceRepository.Instances.Single().Status.Should().Be(RemediationInstanceStatus.ChangeImplemented);
        instanceRepository.Instances.Single().ChangeImplementedUtc.Should().NotBeNull();
    }

    [Fact]
    public async Task AttestChangeImplemented_requires_actor_key()
    {
        InMemoryRemediationInstanceRepository instanceRepository = new();
        Guid instanceId = Guid.NewGuid();
        instanceRepository.Instances.Add(CreateInstance(instanceId, RemediationInstanceStatus.Executed));

        RemediationInstanceService sut = CreateSut(
            instanceRepository,
            new InMemoryRemediationPatternMatchRepository(),
            new InMemoryRemediationPatternRepository());

        RemediationInstanceOperationResult result = await sut.AttestChangeImplementedAsync(
            CreateScope(),
            instanceId,
            " ");

        result.Succeeded.Should().BeFalse();
        result.ErrorMessage.Should().Be("ActorKey is required.");
        instanceRepository.Instances.Single().Status.Should().Be(RemediationInstanceStatus.Executed);
    }

    [Fact]
    public async Task Verify_from_executed_fails_before_loading_snapshots()
    {
        InMemoryRemediationInstanceRepository instanceRepository = new();
        Guid instanceId = Guid.NewGuid();
        instanceRepository.Instances.Add(CreateInstance(
            instanceId,
            RemediationInstanceStatus.Executed,
            executionSnapshotId: SnapshotA));

        RemediationInstanceService sut = CreateSut(
            instanceRepository,
            new InMemoryRemediationPatternMatchRepository(),
            new InMemoryRemediationPatternRepository());

        RemediationInstanceOperationResult result = await sut.VerifyAsync(
            CreateScope(),
            instanceId,
            SnapshotB,
            "verifier");

        result.Succeeded.Should().BeFalse();
        result.ErrorMessage.Should().Be("Only change-implemented instances may be verified.");
    }

    [Fact]
    public void Guard_does_not_allow_executed_to_verify_or_fail()
    {
        RemediationInstanceGuard.CanTransition(
            RemediationInstanceStatus.Executed,
            RemediationInstanceStatus.Verified,
            out _).Should().BeFalse();
        RemediationInstanceGuard.CanTransition(
            RemediationInstanceStatus.Executed,
            RemediationInstanceStatus.VerificationFailed,
            out _).Should().BeFalse();
    }

    [Fact]
    public async Task Verify_fails_when_verification_snapshot_is_not_later_than_attestation()
    {
        InMemoryRemediationInstanceRepository instanceRepository = new();
        Guid instanceId = Guid.NewGuid();
        instanceRepository.Instances.Add(CreateInstance(
            instanceId,
            RemediationInstanceStatus.ChangeImplemented,
            executionSnapshotId: SnapshotA,
            changeImplementedUtc: new DateTime(2026, 9, 27, 12, 1, 0, DateTimeKind.Utc),
            cloudResourceId: CloudResourceId));

        InMemoryRemediationPatternRepository patternRepository = new();
        patternRepository.Versions.Add(CreateVersion(
            RemediationPatternStatus.Approved,
            RemediationAutomationLevel.Guided));

        InMemorySnapshotRepository snapshotRepository = new();
        snapshotRepository.Snapshots[SnapshotA] = CreateSnapshot(
            SnapshotA,
            Guid.NewGuid(),
            present: true,
            capturedUtc: new DateTime(2026, 9, 27, 12, 0, 0, DateTimeKind.Utc));
        snapshotRepository.Snapshots[SnapshotB] = CreateSnapshot(
            SnapshotB,
            Guid.NewGuid(),
            present: true,
            capturedUtc: new DateTime(2026, 9, 27, 12, 1, 0, DateTimeKind.Utc));

        RemediationInstanceService sut = CreateSut(
            instanceRepository,
            new InMemoryRemediationPatternMatchRepository(),
            patternRepository,
            snapshotRepository: snapshotRepository);

        RemediationInstanceOperationResult result = await sut.VerifyAsync(
            CreateScope(),
            instanceId,
            SnapshotB,
            "verifier");

        result.Succeeded.Should().BeFalse();
        result.Blockers.Should().ContainSingle(blocker =>
            blocker.Contains("strictly later than the change implementation attestation"));
    }

    [Theory]
    [InlineData("observed")]
    [InlineData("redacted")]
    [InlineData("missing")]
    public async Task Verify_with_later_snapshot_requires_collected_property_evidence(string evidenceState)
    {
        InMemoryRemediationInstanceRepository instanceRepository = new();
        Guid instanceId = Guid.NewGuid();
        Guid resourceRowId = Guid.NewGuid();

        instanceRepository.Instances.Add(CreateInstance(
            instanceId,
            RemediationInstanceStatus.ChangeImplemented,
            executionSnapshotId: SnapshotA,
            changeImplementedUtc: new DateTime(2026, 9, 27, 12, 0, 30, DateTimeKind.Utc),
            cloudResourceId: CloudResourceId));

        InMemoryRemediationPatternRepository patternRepository = new();
        patternRepository.Versions.Add(CreateVersion(
            RemediationPatternStatus.Approved,
            RemediationAutomationLevel.Guided,
            content: new RemediationPatternVersionContent
            {
                ControlObjective = "Restrict inbound",
                Execution = new RemediationPatternExecutionDefinition
                {
                    VerificationQueries =
                    [
                        "snapshot.resource.present",
                        "property:enablePublicNetworkAccess=false",
                    ],
                },
                Rollback = new RemediationPatternRollbackDefinition { RunbookRef = "rb-1" },
            }));

        InMemorySnapshotRepository snapshotRepository = new();
        snapshotRepository.Snapshots[SnapshotA] = CreateSnapshot(
            SnapshotA,
            resourceRowId,
            present: true,
            capturedUtc: new DateTime(2026, 9, 27, 12, 0, 0, DateTimeKind.Utc));
        snapshotRepository.Snapshots[SnapshotB] = CreateSnapshot(
            SnapshotB,
            resourceRowId,
            present: true,
            includeDisabledPublicAccess: evidenceState != "missing",
            capturedUtc: new DateTime(2026, 9, 27, 12, 1, 0, DateTimeKind.Utc));

        if (evidenceState == "redacted")
        {
            AzureInventorySnapshotDetailReadModel original = snapshotRepository.Snapshots[SnapshotB];
            snapshotRepository.Snapshots[SnapshotB] = new AzureInventorySnapshotDetailReadModel
            {
                Header = original.Header,
                Resources = original.Resources,
                Properties = [new AzureInventoryResourcePropertyReadModel
                {
                    ResourceRowId = resourceRowId,
                    PropertyKey = "enablePublicNetworkAccess",
                    PropertyValue = "false",
                    IsRedacted = true,
                }],
            };
        }

        RemediationInstanceService sut = CreateSut(
            instanceRepository,
            new InMemoryRemediationPatternMatchRepository { ActiveMatch = CreateMatch(RemediationPatternMatchKind.ExactMatch) },
            patternRepository,
            snapshotRepository: snapshotRepository);

        RemediationInstanceOperationResult verifyResult = await sut.VerifyAsync(
            CreateScope(),
            instanceId,
            SnapshotB,
            "verifier");

        if (evidenceState != "observed")
        {
            verifyResult.Succeeded.Should().BeFalse();
            verifyResult.Blockers.Should().Contain(blocker => blocker.StartsWith("Insufficient evidence:", StringComparison.Ordinal));
            RemediationInstanceRecord persisted = instanceRepository.Instances.Single(instance => instance.InstanceId == instanceId);
            persisted.Status.Should().Be(RemediationInstanceStatus.VerificationFailed);
            persisted.VerificationResultJson.Should().Contain("Insufficient evidence:");
            (await sut.CloseAsync(CreateScope(), instanceId, "closer")).Succeeded.Should().BeFalse();
            return;
        }

        verifyResult.Succeeded.Should().BeTrue();
        verifyResult.Status.Should().Be(RemediationInstanceStatus.Verified);

        RemediationInstanceOperationResult closeResult = await sut.CloseAsync(CreateScope(), instanceId, "closer");

        closeResult.Succeeded.Should().BeTrue();
        closeResult.Status.Should().Be(RemediationInstanceStatus.Closed);
    }

    [Fact]
    public async Task Verify_fails_when_execution_snapshot_cannot_be_loaded()
    {
        InMemoryRemediationInstanceRepository instanceRepository = new();
        Guid instanceId = Guid.NewGuid();
        instanceRepository.Instances.Add(CreateInstance(
            instanceId,
            RemediationInstanceStatus.ChangeImplemented,
            executionSnapshotId: SnapshotA,
            changeImplementedUtc: new DateTime(2026, 9, 27, 12, 0, 30, DateTimeKind.Utc),
            cloudResourceId: CloudResourceId));

        InMemoryRemediationPatternRepository patternRepository = new();
        patternRepository.Versions.Add(CreateVersion(
            RemediationPatternStatus.Approved,
            RemediationAutomationLevel.Guided));

        InMemorySnapshotRepository snapshotRepository = new();
        snapshotRepository.Snapshots[SnapshotB] = CreateSnapshot(
            SnapshotB,
            Guid.NewGuid(),
            present: true,
            capturedUtc: new DateTime(2026, 9, 27, 12, 1, 0, DateTimeKind.Utc));

        RemediationInstanceService sut = CreateSut(
            instanceRepository,
            new InMemoryRemediationPatternMatchRepository(),
            patternRepository,
            snapshotRepository: snapshotRepository);

        RemediationInstanceOperationResult result = await sut.VerifyAsync(
            CreateScope(),
            instanceId,
            SnapshotB,
            "verifier");

        result.Succeeded.Should().BeFalse();
        result.ErrorMessage.Should().Be("Execution inventory snapshot was not found.");
        instanceRepository.Evidence.Should().BeEmpty();
        instanceRepository.Instances.Single().Status.Should().Be(RemediationInstanceStatus.ChangeImplemented);
    }

    [Fact]
    public async Task CreateFromMatch_without_path_id_does_not_set_narrative()
    {
        InMemoryRemediationInstanceRepository instanceRepository = new();
        InMemoryRemediationPatternMatchRepository matchRepository = new();
        matchRepository.ActiveMatch = CreateMatch(RemediationPatternMatchKind.ExactMatch);

        InMemoryRemediationPatternRepository patternRepository = new();
        patternRepository.Versions.Add(CreateVersion(RemediationPatternStatus.Approved));

        Mock<IOperationalSecurityFindingRepository> findingRepository = new();
        findingRepository
            .Setup(repository => repository.TryGetByIdInScopeAsync(
                ProjectScopeKey.Create(TenantId, WorkspaceId, ProjectId),
                FindingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateOperationalFinding(pathId: null));

        RemediationInstanceService sut = CreateSut(
            instanceRepository,
            matchRepository,
            patternRepository,
            findingRepository: findingRepository.Object);

        RemediationInstanceOperationResult result =
            await sut.CreateFromMatchAsync(CreateScope(), FindingId, "creator");

        result.Succeeded.Should().BeTrue();
        RemediationInstanceRecord instance = instanceRepository.Instances.Single();
        instance.PathId.Should().BeNull();
        instance.PathNarrativeJson.Should().BeNull();
    }

    [Fact]
    public async Task CreateFromMatch_with_path_id_persists_structured_narrative()
    {
        Guid pathId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

        InMemoryRemediationInstanceRepository instanceRepository = new();
        InMemoryRemediationPatternMatchRepository matchRepository = new();
        matchRepository.ActiveMatch = CreateMatch(RemediationPatternMatchKind.ExactMatch);

        InMemoryRemediationPatternRepository patternRepository = new();
        patternRepository.Versions.Add(CreateVersion(RemediationPatternStatus.Approved));

        Mock<IOperationalSecurityFindingRepository> findingRepository = new();
        findingRepository
            .Setup(repository => repository.TryGetByIdInScopeAsync(
                ProjectScopeKey.Create(TenantId, WorkspaceId, ProjectId),
                FindingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateOperationalFinding(pathId: pathId));

        RemediationPathNarrative expectedNarrative = new()
        {
            PathId = pathId,
            PathKind = PathKind.IntendedReachability.ToString(),
            PathConfidenceBand = PathConfidenceBand.HighlyLikely.ToString(),
            ProblemStatement = "Intended reachability path breaks isolation.",
            WhyItMatters = "Highly likely path.",
            ExposureSummary = "Exposure summary.",
            AffectedDependencyCloudResourceIds = [CloudResourceId],
            RecommendedChange = "Disable public access.",
            BlastRadiusWarning = $"CloudResourceIds: {CloudResourceId:D}",
            SafeRolloutSteps = ["Create private endpoint"],
            VerificationQueries = ["property:enablePublicNetworkAccess=false"],
            WeakestHopReason = "Public access enabled.",
            CanonicalHopHashHex = Convert.ToHexStringLower(Enumerable.Repeat((byte)0x11, 32).ToArray()),
        };

        Mock<IRemediationPathNarrativeBuilder> narrativeBuilder = new();
        narrativeBuilder
            .Setup(builder => builder.TryBuildAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<OperationalSecurityFindingRecord>(),
                It.IsAny<RemediationPatternVersionRecord>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedNarrative);

        RemediationInstanceService sut = CreateSut(
            instanceRepository,
            matchRepository,
            patternRepository,
            findingRepository: findingRepository.Object,
            pathNarrativeBuilder: narrativeBuilder.Object);

        RemediationInstanceOperationResult result =
            await sut.CreateFromMatchAsync(CreateScope(), FindingId, "creator");

        result.Succeeded.Should().BeTrue();

        RemediationInstanceRecord instance = instanceRepository.Instances.Single();
        instance.PathId.Should().Be(pathId);
        instance.PathNarrativeJson.Should().NotBeNullOrWhiteSpace();

        RemediationPathNarrative? persisted =
            RemediationPathNarrativeJson.TryDeserialize(instance.PathNarrativeJson);

        persisted.Should().NotBeNull();
        persisted!.ProblemStatement.Should().Be(expectedNarrative.ProblemStatement);
        persisted.BlastRadiusWarning.Should().Contain(CloudResourceId.ToString("D"));
        persisted.VerificationQueries.Should().Contain("property:enablePublicNetworkAccess=false");
    }

    [Fact]
    public void Remediation_instance_service_source_has_no_cloud_apply_commands()
    {
        string source = File.ReadAllText(
            Path.Combine(
                AppContext.BaseDirectory,
                "..",
                "..",
                "..",
                "..",
                "ArchLucid.Application",
                "InfraEvidence",
                "RemediationInstances",
                "RemediationInstanceService.cs"));

        string normalized = source.Replace(" ", string.Empty, StringComparison.Ordinal);
        normalized.Should().NotContain("terraformapply", "execute must not invoke terraform apply");
        normalized.Should().NotContain("arm.Put", "execute must not invoke ARM PUT");
        normalized.Should().NotContain("arm.Patch", "execute must not invoke ARM PATCH");
        normalized.Should().NotContain("arm.Delete", "execute must not invoke ARM DELETE");
    }

    [Fact]
    public async Task ApproveAsync_atomically_records_frozen_pattern_and_preflight_provenance()
    {
        InMemoryRemediationInstanceRepository instances = new();
        Guid instanceId = Guid.NewGuid();
        instances.Instances.Add(CreateInstance(
            instanceId, RemediationInstanceStatus.PreflightPassed,
            preflightSnapshotId: SnapshotA,
            preflightResultJson: PreflightReceipt(),
            rowVersion: new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }));

        RemediationInstanceService sut = CreateSut(
            instances, new InMemoryRemediationPatternMatchRepository(),
            new InMemoryRemediationPatternRepository());

        RemediationInstanceOperationResult result =
            await sut.ApproveAsync(CreateScope(), instanceId, "independent-approver");

        result.Succeeded.Should().BeTrue();
        result.Status.Should().Be(RemediationInstanceStatus.Approved);
        instances.Instances.Should().ContainSingle();
        instances.Instances[0].ApprovedByActorKey.Should().Be("independent-approver");
        instances.Instances[0].FrozenPatternVersion.Should().Be("1.0.0");
        instances.Instances[0].PatternVersionId.Should().Be(VersionId);
        instances.Evidence.Should().ContainSingle();
        RemediationEvidenceRecord evidence = instances.Evidence[0];
        evidence.Phase.Should().Be(RemediationEvidencePhase.Approval);
        evidence.TenantId.Should().Be(TenantId);
        evidence.InstanceId.Should().Be(instanceId);
        evidence.ActorKey.Should().Be("independent-approver");
        using JsonDocument document = JsonDocument.Parse(evidence.PayloadJson);
        JsonElement proof = document.RootElement;
        proof.GetProperty("kind").GetString().Should()
            .Be("remediation-instance-approval-provenance");
        proof.GetProperty("patternVersionId").GetGuid().Should().Be(VersionId);
        proof.GetProperty("frozenPatternVersion").GetString().Should().Be("1.0.0");
        proof.GetProperty("preflightSnapshotId").GetGuid().Should().Be(SnapshotA);
        proof.GetProperty("preflightResultSha256").GetString().Should()
            .MatchRegex("^[a-f0-9]{64}$");
        proof.GetProperty("expectedRowVersion").GetString().Should().Be("0102030405060708");
        proof.TryGetProperty("forwardSteps", out _).Should().BeFalse(
            "an approved pattern preflight is not an independently approved FND-015 plan");
    }

    [Theory]
    [InlineData("no-snapshot")]
    [InlineData("no-result")]
    [InlineData("no-rowversion")]
    [InlineData("self-approval")]
    public async Task ApproveAsync_rejects_incomplete_or_self_approved_preflight_without_evidence(string defect)
    {
        InMemoryRemediationInstanceRepository instances = new();
        Guid instanceId = Guid.NewGuid();
        instances.Instances.Add(CreateInstance(
            instanceId, RemediationInstanceStatus.PreflightPassed,
            preflightSnapshotId: defect == "no-snapshot" ? null : SnapshotA,
            preflightResultJson: defect == "no-result" ? null : PreflightReceipt(),
            rowVersion: defect == "no-rowversion" ? null : new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }));
        RemediationInstanceService sut = CreateSut(
            instances, new InMemoryRemediationPatternMatchRepository(),
            new InMemoryRemediationPatternRepository());

        RemediationInstanceOperationResult outcome = await sut.ApproveAsync(
            CreateScope(), instanceId, defect == "self-approval" ? "creator" : "reviewer");

        outcome.Succeeded.Should().BeFalse();
        instances.Instances[0].Status.Should().Be(RemediationInstanceStatus.PreflightPassed);
        instances.Evidence.Should().BeEmpty();
    }

    [Theory]
    [InlineData("race")]
    [InlineData("evidence-failure")]
    public async Task ApproveAsync_failed_atomic_commit_leaves_no_approval_or_evidence(string failure)
    {
        InMemoryRemediationInstanceRepository instances = new();
        Guid instanceId = Guid.NewGuid();
        instances.Instances.Add(CreateInstance(
            instanceId, RemediationInstanceStatus.PreflightPassed,
            preflightSnapshotId: SnapshotA,
            preflightResultJson: PreflightReceipt(),
            rowVersion: new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }));
        if (failure == "race")
        {
            instances.BeforeApprovalCommit = () => instances.Instances[0] = CreateInstance(
                instanceId, RemediationInstanceStatus.PreflightPassed,
                preflightSnapshotId: SnapshotA,
                preflightResultJson: PreflightReceipt(),
                rowVersion: new byte[] { 8, 7, 6, 5, 4, 3, 2, 1 });
        }
        else
        {
            instances.FailApprovalEvidenceInsert = true;
        }

        RemediationInstanceService sut = CreateSut(
            instances, new InMemoryRemediationPatternMatchRepository(),
            new InMemoryRemediationPatternRepository());

        Func<Task> act = async () => await sut.ApproveAsync(
            CreateScope(), instanceId, "independent-approver");

        await act.Should().ThrowAsync<InvalidOperationException>();
        instances.Instances[0].Status.Should().Be(RemediationInstanceStatus.PreflightPassed);
        instances.Instances[0].ApprovedByActorKey.Should().BeNull();
        instances.Evidence.Should().BeEmpty();
    }

    [Fact]
    public async Task ApproveAsync_foreign_project_instance_returns_not_found()
    {
        InMemoryRemediationInstanceRepository instanceRepository = new();
        Guid instanceId = Guid.NewGuid();
        instanceRepository.Instances.Add(CreateInstance(
            instanceId,
            RemediationInstanceStatus.PreflightPassed,
            projectId: Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee")));

        RemediationInstanceService sut = CreateSut(
            instanceRepository,
            new InMemoryRemediationPatternMatchRepository(),
            new InMemoryRemediationPatternRepository());

        RemediationInstanceOperationResult result =
            await sut.ApproveAsync(CreateScope(), instanceId, "approver");

        result.Succeeded.Should().BeFalse();
        result.ErrorMessage.Should().Be("Remediation instance was not found.");
        instanceRepository.Instances.Single().Status.Should().Be(RemediationInstanceStatus.PreflightPassed);
    }

    [Theory]
    [InlineData("tenant")]
    [InlineData("workspace")]
    [InlineData("project")]
    public async Task ApproveAsync_rejects_cross_scope_instance_without_mutating_owner_record(string foreignDimension)
    {
        InMemoryRemediationInstanceRepository instances = new();
        Guid instanceId = Guid.NewGuid();
        instances.Instances.Add(CreateInstance(instanceId, RemediationInstanceStatus.PreflightPassed));

        ScopeContext foreignScope = new()
        {
            TenantId = foreignDimension == "tenant" ? Guid.NewGuid() : TenantId,
            WorkspaceId = foreignDimension == "workspace" ? Guid.NewGuid() : WorkspaceId,
            ProjectId = foreignDimension == "project" ? Guid.NewGuid() : ProjectId,
        };

        RemediationInstanceService service = CreateSut(
            instances,
            new InMemoryRemediationPatternMatchRepository(),
            new InMemoryRemediationPatternRepository());

        RemediationInstanceOperationResult denied =
            await service.ApproveAsync(foreignScope, instanceId, "approver");

        denied.Succeeded.Should().BeFalse();
        denied.ErrorMessage.Should().Be("Remediation instance was not found.");
        instances.Instances.Should().ContainSingle();
        instances.Instances[0].Status.Should().Be(RemediationInstanceStatus.PreflightPassed);
    }

    [Fact]
    public async Task Passing_verify_with_control_and_snapshot_writes_one_association_and_detail_lists_it()
    {
        Guid controlId = Guid.Parse("abababab-abab-abab-abab-abababababab");
        Guid assessmentId = Guid.Parse("cdcdcdcd-cdcd-cdcd-cdcd-cdcdcdcdcdcd");
        PassingVerifyHarness harness = ArrangePassingVerify(controlId, assessmentId);

        RemediationInstanceOperationResult result = await harness.Service.VerifyAsync(
            CreateScope(),
            harness.InstanceId,
            SnapshotB,
            "verifier");

        result.Succeeded.Should().BeTrue();
        result.Status.Should().Be(RemediationInstanceStatus.Verified);

        IReadOnlyList<VerifiedRemediationControlAssociationRecord> rows =
            await harness.Associations.ListByInstanceAsync(CreateScope().ToProjectScopeKey(), harness.InstanceId);

        rows.Should().ContainSingle();
        rows[0].InstanceId.Should().Be(harness.InstanceId);
        rows[0].VerificationSnapshotId.Should().Be(SnapshotB);
        rows[0].ControlId.Should().Be(controlId);
        rows[0].AssessmentId.Should().Be(assessmentId);

        RemediationInstanceDetail? detail = await CreateQuery(harness).TryGetInstanceAsync(CreateScope(), harness.InstanceId);

        detail.Should().NotBeNull();
        detail!.VerifiedRemediationAssociations.Should().ContainSingle();
        VerifiedRemediationAssociationIdentifier listed = detail.VerifiedRemediationAssociations[0];
        listed.AssociationId.Should().Be(rows[0].AssociationId);
        listed.InstanceId.Should().Be(harness.InstanceId);
        listed.VerificationSnapshotId.Should().Be(SnapshotB);
        listed.ControlId.Should().Be(controlId);
        listed.AssessmentId.Should().Be(assessmentId);
        listed.CreatedUtc.Should().Be(rows[0].CreatedUtc);
        listed.UpdatedUtc.Should().Be(rows[0].UpdatedUtc);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Shared_change_with_partial_rollout_verifies_only_the_updated_target(bool unchangedRowFirst)
    {
        // FND-145 shared-rollout: only alpha has matching post-change runtime evidence.
        Guid controlId = Guid.NewGuid();
        PassingVerifyHarness harness = ArrangePassingVerify(controlId, assessmentId: null);
        Guid unchangedInstanceId = Guid.NewGuid();
        Guid unchangedResourceId = Guid.NewGuid();
        Guid unchangedRowId = Guid.NewGuid();
        DateTime executionUtc = new(2026, 9, 27, 12, 0, 0, DateTimeKind.Utc);
        harness.Instances.Instances.Add(CreateInstance(
            unchangedInstanceId,
            RemediationInstanceStatus.ChangeImplemented,
            executionSnapshotId: SnapshotA,
            changeImplementedUtc: executionUtc.AddSeconds(30),
            cloudResourceId: unchangedResourceId,
            controlId: controlId,
            rowVersion: new byte[] { 1, 2, 3, 4, 5, 6, 7, 9 },
            findingId: Guid.NewGuid()));

        AddTwoTargetSnapshot(SnapshotA, "true");
        AddTwoTargetSnapshot(SnapshotB, "false");

        ScopeContext scope = CreateScope();
        RemediationInstanceOperationResult updated = await harness.Service.VerifyAsync(
            scope, harness.InstanceId, SnapshotB, "verifier");
        RemediationInstanceOperationResult unchanged = await harness.Service.VerifyAsync(
            scope, unchangedInstanceId, SnapshotB, "verifier");

        updated.Succeeded.Should().BeTrue();
        updated.Status.Should().Be(RemediationInstanceStatus.Verified);
        unchanged.Succeeded.Should().BeFalse();
        unchanged.Blockers.Should().Contain(blocker => blocker.Contains("found 'true'", StringComparison.Ordinal));
        harness.Instances.Instances.Single(row => row.InstanceId == unchangedInstanceId)
            .Status.Should().Be(RemediationInstanceStatus.VerificationFailed);
        (await harness.Associations.ListByInstanceAsync(scope.ToProjectScopeKey(), harness.InstanceId))
            .Should().ContainSingle(row => row.VerificationSnapshotId == SnapshotB);
        (await harness.Associations.ListByInstanceAsync(scope.ToProjectScopeKey(), unchangedInstanceId))
            .Should().BeEmpty();

        RemediationInstanceOperationResult closeUnchanged = await harness.Service.CloseAsync(
            scope, unchangedInstanceId, "verifier");
        closeUnchanged.Succeeded.Should().BeFalse();
        closeUnchanged.ErrorMessage.Should().Be("Only verified instances may be closed.");

        void AddTwoTargetSnapshot(Guid snapshotId, string updatedTargetValue)
        {
            AzureInventorySnapshotDetailReadModel original = harness.Snapshots.Snapshots[snapshotId];
            AzureInventoryResourceRecord updatedTarget = original.Resources.Single();
            AzureInventoryResourceRecord unchangedTarget = new()
            {
                ResourceRowId = unchangedRowId, SnapshotId = snapshotId, TenantId = TenantId,
                CloudResourceId = unchangedResourceId, SubscriptionId = updatedTarget.SubscriptionId,
                ResourceType = updatedTarget.ResourceType, AzureResourceId = updatedTarget.AzureResourceId + "-unchanged",
            };
            AzureInventoryResourcePropertyReadModel updatedProperty = new()
            {
                ResourceRowId = updatedTarget.ResourceRowId,
                PropertyKey = "enablePublicNetworkAccess", PropertyValue = updatedTargetValue,
            };
            AzureInventoryResourcePropertyReadModel unchangedProperty = new()
            {
                ResourceRowId = unchangedRowId, PropertyKey = "enablePublicNetworkAccess", PropertyValue = "true",
            };
            harness.Snapshots.Snapshots[snapshotId] = new AzureInventorySnapshotDetailReadModel
            {
                Header = original.Header,
                Resources = unchangedRowFirst ? [unchangedTarget, updatedTarget] : [updatedTarget, unchangedTarget],
                Properties = unchangedRowFirst ? [unchangedProperty, updatedProperty] : [updatedProperty, unchangedProperty],
            };
        }
    }

    [Fact]
    public async Task Passing_verify_again_for_the_same_snapshot_and_control_updates_the_existing_row()
    {
        Guid controlId = Guid.Parse("abababab-abab-abab-abab-abababababab");
        PassingVerifyHarness harness = ArrangePassingVerify(controlId, assessmentId: null);

        await harness.Service.VerifyAsync(CreateScope(), harness.InstanceId, SnapshotB, "verifier");
        VerifiedRemediationControlAssociationRecord first = (await harness.Associations.ListByInstanceAsync(
            CreateScope().ToProjectScopeKey(),
            harness.InstanceId)).Single();

        await ReopenForVerificationAsync(harness.Instances, harness.InstanceId);

        RemediationInstanceOperationResult second = await harness.Service.VerifyAsync(
            CreateScope(),
            harness.InstanceId,
            SnapshotB,
            "verifier");

        second.Succeeded.Should().BeTrue();

        IReadOnlyList<VerifiedRemediationControlAssociationRecord> rows =
            await harness.Associations.ListByInstanceAsync(CreateScope().ToProjectScopeKey(), harness.InstanceId);

        rows.Should().ContainSingle();
        rows[0].AssociationId.Should().Be(first.AssociationId);
        rows[0].CreatedUtc.Should().Be(first.CreatedUtc);
        rows[0].UpdatedUtc.Should().BeOnOrAfter(first.UpdatedUtc);
    }

    [Fact]
    public async Task Passing_verify_with_a_new_snapshot_inserts_a_second_association()
    {
        Guid controlId = Guid.Parse("abababab-abab-abab-abab-abababababab");
        Guid laterSnapshotId = Guid.Parse("12121212-1212-1212-1212-121212121212");
        PassingVerifyHarness harness = ArrangePassingVerify(controlId, assessmentId: null);
        AddPassingSnapshot(
            harness.Snapshots,
            laterSnapshotId,
            harness.ResourceRowId,
            new DateTime(2026, 9, 27, 12, 2, 0, DateTimeKind.Utc));

        await harness.Service.VerifyAsync(CreateScope(), harness.InstanceId, SnapshotB, "verifier");
        await ReopenForVerificationAsync(harness.Instances, harness.InstanceId);

        RemediationInstanceOperationResult second = await harness.Service.VerifyAsync(
            CreateScope(),
            harness.InstanceId,
            laterSnapshotId,
            "verifier");

        second.Succeeded.Should().BeTrue();

        IReadOnlyList<VerifiedRemediationControlAssociationRecord> rows =
            await harness.Associations.ListByInstanceAsync(CreateScope().ToProjectScopeKey(), harness.InstanceId);

        rows.Should().HaveCount(2);
        rows.Select(row => row.VerificationSnapshotId).Should().BeEquivalentTo([SnapshotB, laterSnapshotId]);
    }

    [Fact]
    public async Task Passing_verify_with_null_control_id_succeeds_and_writes_no_row() =>
        await AssertMissingControlWritesNoRowAsync(null);

    [Fact]
    public async Task Passing_verify_with_empty_control_id_succeeds_and_writes_no_row() =>
        await AssertMissingControlWritesNoRowAsync(Guid.Empty);

    [Fact]
    public async Task Failed_verify_writes_no_row_and_leaves_an_older_association()
    {
        Guid controlId = Guid.Parse("abababab-abab-abab-abab-abababababab");
        Guid failingSnapshotId = Guid.Parse("13131313-1313-1313-1313-131313131313");
        PassingVerifyHarness harness = ArrangePassingVerify(controlId, assessmentId: null);
        AddSnapshot(
            harness.Snapshots,
            failingSnapshotId,
            harness.ResourceRowId,
            present: true,
            includeDisabledPublicAccess: false,
            capturedUtc: new DateTime(2026, 9, 27, 12, 3, 0, DateTimeKind.Utc));

        await harness.Service.VerifyAsync(CreateScope(), harness.InstanceId, SnapshotB, "verifier");
        VerifiedRemediationControlAssociationRecord original = (await harness.Associations.ListByInstanceAsync(
            CreateScope().ToProjectScopeKey(),
            harness.InstanceId)).Single();

        await ReopenForVerificationAsync(harness.Instances, harness.InstanceId);

        RemediationInstanceOperationResult failed = await harness.Service.VerifyAsync(
            CreateScope(),
            harness.InstanceId,
            failingSnapshotId,
            "verifier");

        failed.Succeeded.Should().BeFalse();
        harness.Instances.Instances.Single().Status.Should().Be(RemediationInstanceStatus.VerificationFailed);

        IReadOnlyList<VerifiedRemediationControlAssociationRecord> rows =
            await harness.Associations.ListByInstanceAsync(CreateScope().ToProjectScopeKey(), harness.InstanceId);

        rows.Should().ContainSingle();
        rows[0].AssociationId.Should().Be(original.AssociationId);
        rows[0].VerificationSnapshotId.Should().Be(SnapshotB);
    }

    [Fact]
    public async Task Another_tenants_detail_does_not_include_the_association()
    {
        Guid controlId = Guid.Parse("abababab-abab-abab-abab-abababababab");
        PassingVerifyHarness harness = ArrangePassingVerify(controlId, assessmentId: null);
        await harness.Service.VerifyAsync(CreateScope(), harness.InstanceId, SnapshotB, "verifier");
        VerifiedRemediationControlAssociationRecord ownerRow = (await harness.Associations.ListByInstanceAsync(
            CreateScope().ToProjectScopeKey(),
            harness.InstanceId)).Single();

        Guid otherTenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaab");
        await harness.Associations.UpsertAsync(
            ProjectScopeKey.Create(otherTenantId, WorkspaceId, ProjectId),
            new VerifiedRemediationControlAssociationRecord
            {
                AssociationId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbc"),
                TenantId = otherTenantId,
                WorkspaceId = WorkspaceId,
                ProjectId = ProjectId,
                InstanceId = harness.InstanceId,
                VerificationSnapshotId = SnapshotB,
                ControlId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccd"),
                CreatedUtc = DateTime.UtcNow,
                UpdatedUtc = DateTime.UtcNow,
            });

        RemediationInstanceQueryService query = CreateQuery(harness);
        RemediationInstanceDetail? otherDetail = await query.TryGetInstanceAsync(
            new ScopeContext
            {
                TenantId = otherTenantId,
                WorkspaceId = WorkspaceId,
                ProjectId = ProjectId,
            },
            harness.InstanceId);

        otherDetail.Should().BeNull();

        RemediationInstanceDetail? ownerDetail = await query.TryGetInstanceAsync(CreateScope(), harness.InstanceId);
        ownerDetail.Should().NotBeNull();
        ownerDetail!.VerifiedRemediationAssociations.Should().ContainSingle();
        ownerDetail.VerifiedRemediationAssociations[0].AssociationId.Should().Be(ownerRow.AssociationId);
    }

    [Fact]
    public async Task Passing_verify_restores_the_instance_when_the_association_upsert_fails()
    {
        Guid controlId = Guid.Parse("abababab-abab-abab-abab-abababababab");
        PassingVerifyHarness harness = ArrangePassingVerify(
            controlId,
            assessmentId: null,
            associations: new ThrowingAssociationRepository());

        RemediationInstanceOperationResult result = await harness.Service.VerifyAsync(
            CreateScope(),
            harness.InstanceId,
            SnapshotB,
            "verifier");

        result.Succeeded.Should().BeFalse();
        result.ErrorMessage.Should().Be("Verified remediation association could not be saved.");
        harness.Instances.Instances.Single().Status.Should().Be(RemediationInstanceStatus.ChangeImplemented);
        harness.Instances.Instances.Single().VerificationSnapshotId.Should().BeNull();
    }

    [Fact]
    public async Task Failed_association_cannot_restore_over_a_newer_concurrent_remediation_state()
    {
        Guid controlId = Guid.NewGuid();
        Mock<IVerifiedRemediationControlAssociationRepository> associations = new();
        PassingVerifyHarness harness = ArrangePassingVerify(
            controlId, assessmentId: null, associations: associations.Object);

        associations.Setup(repository => repository.UpsertAsync(
                It.IsAny<ProjectScopeKey>(),
                It.IsAny<VerifiedRemediationControlAssociationRecord>(),
                It.IsAny<CancellationToken>()))
            .Returns((ProjectScopeKey scope,
                      VerifiedRemediationControlAssociationRecord ignoredAssociation,
                      CancellationToken ignoredToken) =>
            {
                RemediationInstanceRecord current = harness.Instances.Instances.Single();
                current.Status.Should().Be(RemediationInstanceStatus.Verified);
                current.RowVersion.Should().HaveCount(8);

                // Simulate a separate legitimate writer following verification:
                // current-row CAS succeeds, but recovery must not clobber it.
                harness.Instances.UpdateInstanceInScopeAsync(scope,
                    new RemediationInstanceMutation
                    {
                        InstanceId = current.InstanceId,
                        ExpectedRowVersion = current.RowVersion,
                        Status = RemediationInstanceStatus.Closed,
                        UpdatedUtc = current.UpdatedUtc.AddSeconds(1),
                    }).GetAwaiter().GetResult();

                return Task.FromException<VerifiedRemediationControlAssociationRecord>(
                    new InvalidOperationException("Association insert unavailable."));
            });

        Func<Task> verify = () => harness.Service.VerifyAsync(
            CreateScope(), harness.InstanceId, SnapshotB, "verifier");

        AggregateException failure = (await verify.Should()
            .ThrowAsync<AggregateException>()).Which;
        failure.InnerExceptions.Should().HaveCount(2);
        RemediationInstanceRecord latest = harness.Instances.Instances.Single();
        latest.Status.Should().Be(RemediationInstanceStatus.Closed);
        latest.RowVersion.Should().HaveCount(8);
    }

    [Fact]
    public async Task Passing_verify_saves_the_association_when_the_caller_cancels_after_verifying()
    {
        using CancellationTokenSource cancellation = new();
        Guid controlId = Guid.NewGuid();
        Mock<IVerifiedRemediationControlAssociationRepository> associations = new();
        PassingVerifyHarness harness = ArrangePassingVerify(controlId, assessmentId: null, associations.Object);
        associations.Setup(repository => repository.UpsertAsync(
                It.IsAny<ProjectScopeKey>(), It.IsAny<VerifiedRemediationControlAssociationRecord>(),
                It.IsAny<CancellationToken>()))
            .Returns((ProjectScopeKey _, VerifiedRemediationControlAssociationRecord record, CancellationToken ct) =>
            {
                harness.Instances.Instances.Single().Status.Should().Be(RemediationInstanceStatus.Verified);
                cancellation.Cancel();
                return ct.IsCancellationRequested
                    ? Task.FromCanceled<VerifiedRemediationControlAssociationRecord>(ct)
                    : Task.FromResult(record);
            });

        RemediationInstanceOperationResult result = await harness.Service.VerifyAsync(
            CreateScope(), harness.InstanceId, SnapshotB, "verifier", cancellation.Token);

        result.Succeeded.Should().BeTrue();
        associations.Verify(repository => repository.UpsertAsync(
            CreateScope().ToProjectScopeKey(),
            It.Is<VerifiedRemediationControlAssociationRecord>(record =>
                record.InstanceId == harness.InstanceId && record.VerificationSnapshotId == SnapshotB && record.ControlId == controlId),
            CancellationToken.None), Times.Once);
    }

    private static async Task AssertMissingControlWritesNoRowAsync(Guid? controlId)
    {
        PassingVerifyHarness harness = ArrangePassingVerify(controlId, assessmentId: null);

        RemediationInstanceOperationResult result = await harness.Service.VerifyAsync(
            CreateScope(),
            harness.InstanceId,
            SnapshotB,
            "verifier");

        result.Succeeded.Should().BeTrue();
        result.Status.Should().Be(RemediationInstanceStatus.Verified);

        IReadOnlyList<VerifiedRemediationControlAssociationRecord> rows =
            await harness.Associations.ListByInstanceAsync(CreateScope().ToProjectScopeKey(), harness.InstanceId);

        rows.Should().BeEmpty();

        RemediationInstanceDetail? detail = await CreateQuery(harness).TryGetInstanceAsync(CreateScope(), harness.InstanceId);
        detail.Should().NotBeNull();
        detail!.VerifiedRemediationAssociations.Should().BeEmpty();
    }

    private static PassingVerifyHarness ArrangePassingVerify(
        Guid? controlId,
        Guid? assessmentId,
        IVerifiedRemediationControlAssociationRepository? associations = null)
    {
        Guid instanceId = Guid.NewGuid();
        Guid resourceRowId = Guid.NewGuid();
        InMemoryRemediationInstanceRepository instanceRepository = new();
        instanceRepository.Instances.Add(CreateInstance(
            instanceId,
            RemediationInstanceStatus.ChangeImplemented,
            executionSnapshotId: SnapshotA,
            changeImplementedUtc: new DateTime(2026, 9, 27, 12, 0, 30, DateTimeKind.Utc),
            cloudResourceId: CloudResourceId,
            controlId: controlId,
            assessmentId: assessmentId,
            rowVersion: new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }));

        InMemoryRemediationPatternRepository patternRepository = new();
        patternRepository.Versions.Add(CreateVersion(
            RemediationPatternStatus.Approved,
            RemediationAutomationLevel.Guided,
            content: new RemediationPatternVersionContent
            {
                ControlObjective = "Restrict inbound",
                Execution = new RemediationPatternExecutionDefinition
                {
                    VerificationQueries =
                    [
                        "snapshot.resource.present",
                        "property:enablePublicNetworkAccess=false",
                    ],
                },
                Rollback = new RemediationPatternRollbackDefinition { RunbookRef = "rb-1" },
            }));

        InMemorySnapshotRepository snapshotRepository = new();
        AddSnapshot(
            snapshotRepository,
            SnapshotA,
            resourceRowId,
            present: true,
            includeDisabledPublicAccess: false,
            capturedUtc: new DateTime(2026, 9, 27, 12, 0, 0, DateTimeKind.Utc));
        AddPassingSnapshot(
            snapshotRepository,
            SnapshotB,
            resourceRowId,
            new DateTime(2026, 9, 27, 12, 1, 0, DateTimeKind.Utc));

        InMemoryVerifiedRemediationControlAssociationRepository storedAssociations = new();
        IVerifiedRemediationControlAssociationRepository associationRepository = associations ?? storedAssociations;

        RemediationInstanceService service = CreateSut(
            instanceRepository,
            new InMemoryRemediationPatternMatchRepository(),
            patternRepository,
            snapshotRepository: snapshotRepository,
            associationRepository: associationRepository);

        return new PassingVerifyHarness
        {
            Instances = instanceRepository,
            Snapshots = snapshotRepository,
            Associations = storedAssociations,
            Service = service,
            InstanceId = instanceId,
            ResourceRowId = resourceRowId,
        };
    }

    private static void AddPassingSnapshot(
        InMemorySnapshotRepository snapshots,
        Guid snapshotId,
        Guid resourceRowId,
        DateTime capturedUtc) =>
        AddSnapshot(
            snapshots,
            snapshotId,
            resourceRowId,
            present: true,
            includeDisabledPublicAccess: true,
            capturedUtc: capturedUtc);

    private static void AddSnapshot(
        InMemorySnapshotRepository snapshots,
        Guid snapshotId,
        Guid resourceRowId,
        bool present,
        bool includeDisabledPublicAccess,
        DateTime capturedUtc)
    {
        ArgumentNullException.ThrowIfNull(snapshots);
        snapshots.Snapshots[snapshotId] = CreateSnapshot(
            snapshotId,
            resourceRowId,
            present,
            includeDisabledPublicAccess,
            capturedUtc);
    }

    private static async Task ReopenForVerificationAsync(
        InMemoryRemediationInstanceRepository repository,
        Guid instanceId)
    {
        ArgumentNullException.ThrowIfNull(repository);

        // VerifyAsync accepts only ChangeImplemented. A later pass puts that status back; it does not add a transition.
        RemediationInstanceRecord current = repository.Instances.Single(row => row.InstanceId == instanceId);
        await ((IRemediationInstanceRepository)repository).UpdateInstanceInScopeAsync(
            CreateScope().ToProjectScopeKey(),
            new RemediationInstanceMutation
            {
                InstanceId = current.InstanceId,
                Status = RemediationInstanceStatus.ChangeImplemented,
                ExpectedRowVersion = current.RowVersion,
                CloudResourceId = current.CloudResourceId,
                PathId = current.PathId,
                PathNarrativeJson = current.PathNarrativeJson,
                AssessmentId = current.AssessmentId,
                ControlId = current.ControlId,
                PreflightSnapshotId = current.PreflightSnapshotId,
                ExecutionSnapshotId = current.ExecutionSnapshotId,
                VerificationSnapshotId = current.VerificationSnapshotId,
                WaveId = current.WaveId,
                PreflightResultJson = current.PreflightResultJson,
                VerificationResultJson = current.VerificationResultJson,
                ApprovedByActorKey = current.ApprovedByActorKey,
                UpdatedUtc = current.UpdatedUtc,
                ApprovedUtc = current.ApprovedUtc,
                ExecutedUtc = current.ExecutedUtc,
                ChangeImplementedUtc = current.ChangeImplementedUtc,
                VerifiedUtc = current.VerifiedUtc,
                ClosedUtc = current.ClosedUtc,
            });
    }

    private static RemediationInstanceQueryService CreateQuery(PassingVerifyHarness harness)
    {
        ArgumentNullException.ThrowIfNull(harness);

        return new RemediationInstanceQueryService(
            new ProjectScopedRemediationInstanceRepositoryAdapter(harness.Instances),
            new ProjectScopedOperationalSecurityFindingRepositoryAdapter(Mock.Of<IOperationalSecurityFindingRepository>()),
            Mock.Of<IRemediationPatternMatchRepository>(),
            Mock.Of<IAuditManualEvidenceRepository>(),
            Mock.Of<IAuthorityQueryService>(),
            Mock.Of<IManifestHashService>(),
            harness.Associations);
    }

    private static RemediationInstanceService CreateSut(
        InMemoryRemediationInstanceRepository instanceRepository,
        InMemoryRemediationPatternMatchRepository matchRepository,
        InMemoryRemediationPatternRepository patternRepository,
        IOperationalSecurityExceptionRepository? exceptionRepository = null,
        InMemorySnapshotRepository? snapshotRepository = null,
        IOperationalSecurityFindingRepository? findingRepository = null,
        IRemediationPathNarrativeBuilder? pathNarrativeBuilder = null,
        ISecurityEvidencePathRepository? pathRepository = null,
        IVerifiedRemediationControlAssociationRepository? associationRepository = null,
        IProjectScopedOperationalSecurityFindingRepository? scopedFindingRepository = null,
        IAuditManualEvidenceRepository? auditLinks = null,
        IAuthorityQueryService? authority = null,
        IArchitectureDiagramReconciliationRepository? reconciliation = null,
        IInfraEvidenceRunReadAccess? runReadAccess = null,
        IAdvisoryTerraformRepresentationService? advisory = null,
        IAuditService? audit = null,
        IOperationalPlanReviewAuthority? reviewAuthority = null,
        TimeProvider? reviewClock = null,
        ArchLucid.Core.Transactions.IArchLucidUnitOfWorkFactory? unitOfWorkFactory = null,
        RemediationSecondOrderWorkbenchAdvisory? secondOrderWorkbenchAdvisory = null) =>
        new(
            new ProjectScopedRemediationInstanceRepositoryAdapter(instanceRepository),
            matchRepository,
            patternRepository,
            exceptionRepository ?? new InMemoryOperationalSecurityExceptionRepository(),
            snapshotRepository ?? new InMemorySnapshotRepository(),
            advisory ?? Mock.Of<IAdvisoryTerraformRepresentationService>(),
            audit ?? Mock.Of<IAuditService>(),
            scopedFindingRepository ?? new ProjectScopedOperationalSecurityFindingRepositoryAdapter(
                findingRepository ?? Mock.Of<IOperationalSecurityFindingRepository>()),
            pathNarrativeBuilder ?? Mock.Of<IRemediationPathNarrativeBuilder>(),
            pathRepository ?? Mock.Of<ISecurityEvidencePathRepository>(),
            auditLinks ?? Mock.Of<IAuditManualEvidenceRepository>(),
            authority ?? Mock.Of<IAuthorityQueryService>(),
            Mock.Of<IManifestHashService>(),
            associationRepository ?? new InMemoryVerifiedRemediationControlAssociationRepository(),
            reconciliation ?? CreateEmptyReconciliationRepository(),
            runReadAccess, reviewAuthority, reviewClock, operationalReviewLogger: null, unitOfWorkFactory, secondOrderWorkbenchAdvisory);

    private static IArchitectureDiagramReconciliationRepository CreateEmptyReconciliationRepository()
    {
        Mock<IArchitectureDiagramReconciliationRepository> reconciliation = new();
        reconciliation.Setup(r => r.ListRunIdsBySnapshotAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Guid>());
        return reconciliation.Object;
    }

    private static ScopeContext CreateScope() =>
        new() { TenantId = TenantId, WorkspaceId = WorkspaceId, ProjectId = ProjectId };

    private static RemediationPatternMatchResultRecord CreateMatch(RemediationPatternMatchKind kind) =>
        new()
        {
            MatchResultId = Guid.NewGuid(),
            TenantId = TenantId,
            FindingId = FindingId,
            PatternId = PatternId,
            VersionId = VersionId,
            PatternKey = "network.nsg-deny",
            PatternVersion = "1.0.0",
            MatchKind = kind,
            MatchSource = RemediationPatternMatchSource.Deterministic,
            ExplainText = "matched",
            IsActive = true,
            MatchedUtc = DateTime.UtcNow,
        };

    private static RemediationPatternVersionRecord CreateVersion(
        RemediationPatternStatus status,
        RemediationAutomationLevel automation = RemediationAutomationLevel.Guided,
        RemediationPatternVersionContent? content = null) =>
        new()
        {
            VersionId = VersionId,
            PatternId = PatternId,
            TenantId = TenantId,
            Version = "1.0.0",
            Status = status,
            ControlObjective = "Restrict inbound",
            ContentJson = JsonSerializer.Serialize(content ?? new RemediationPatternVersionContent
            {
                ControlObjective = "Restrict inbound",
                Execution = new RemediationPatternExecutionDefinition
                {
                    VerificationQueries = ["snapshot.resource.present"],
                },
                Rollback = new RemediationPatternRollbackDefinition { RunbookRef = "rb-rollback" },
            }),
            AutomationLevel = automation,
            AuthorActorKey = "author",
            ApprovedByActorKey = "approver",
            ApprovedUtc = DateTime.UtcNow,
            CreatedUtc = DateTime.UtcNow,
            UpdatedUtc = DateTime.UtcNow,
        };

    private static OperationalSecurityFindingRecord CreateOperationalFinding(Guid? pathId) =>
        new()
        {
            FindingId = FindingId,
            TenantId = TenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
            Provider = CloudProvider.Azure,
            SourceSystem = "Defender",
            SourceFindingId = FindingId.ToString("N"),
            Title = "Test finding",
            Severity = "High",
            Status = OperationalSecurityFindingStatus.Open,
            FirstObservedUtc = DateTime.UtcNow,
            LastObservedUtc = DateTime.UtcNow,
            PathId = pathId,
            CloudResourceId = CloudResourceId,
            PayloadHashSha256 = [],
            CreatedUtc = DateTime.UtcNow,
            UpdatedUtc = DateTime.UtcNow,
        };

    private static RemediationInstanceRecord CreateInstance(
        Guid instanceId,
        RemediationInstanceStatus status,
        Guid? executionSnapshotId = null,
        DateTime? changeImplementedUtc = null,
        Guid? cloudResourceId = null,
        Guid? projectId = null,
        Guid? controlId = null,
        Guid? assessmentId = null,
        Guid? preflightSnapshotId = null,
        string? preflightResultJson = null,
        byte[]? rowVersion = null,
        RemediationAutomationLevel automationLevel = RemediationAutomationLevel.Guided,
        Guid? findingId = null) =>
        new()
        {
            InstanceId = instanceId,
            TenantId = TenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = projectId ?? ProjectId,
            PreflightSnapshotId = preflightSnapshotId,
            PreflightResultJson = preflightResultJson,
            RowVersion = rowVersion,
            FindingId = findingId ?? FindingId,
            PatternId = PatternId,
            PatternVersionId = VersionId,
            PatternKey = "network.nsg-deny",
            FrozenPatternVersion = "1.0.0",
            AutomationLevel = automationLevel,
            Status = status,
            CloudResourceId = cloudResourceId,
            AssessmentId = assessmentId,
            ControlId = controlId,
            ExecutionSnapshotId = executionSnapshotId,
            ChangeImplementedUtc = changeImplementedUtc,
            CreatedByActorKey = "creator",
            CreatedUtc = DateTime.UtcNow,
            UpdatedUtc = DateTime.UtcNow,
        };

    private static AzureInventorySnapshotDetailReadModel CreateSnapshot(
        Guid snapshotId,
        Guid resourceRowId,
        bool present,
        bool includeDisabledPublicAccess = false,
        DateTime? capturedUtc = null,
        Guid? vmId = null)
    {
        AzureInventoryResourceRecord resource = new()
        {
            ResourceRowId = resourceRowId,
            SnapshotId = snapshotId,
            TenantId = TenantId,
            CloudResourceId = CloudResourceId,
            AzureResourceId = vmId is null
                ? "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/networkSecurityGroups/nsg1"
                : "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Compute/virtualMachines/vm1",
            ResourceType = vmId is null ? "Microsoft.Network/networkSecurityGroups" : "Microsoft.Compute/virtualMachines",
            SubscriptionId = "sub",
        };

        List<AzureInventoryResourcePropertyReadModel> properties = [];
        if (present && vmId is Guid vmInstanceId)
        {
            properties.Add(new AzureInventoryResourcePropertyReadModel
            {
                ResourceRowId = resourceRowId,
                PropertyKey = "vmId",
                PropertyValue = vmInstanceId.ToString("D"),
            });
        }

        if (present && includeDisabledPublicAccess)
        {
            properties.Add(new AzureInventoryResourcePropertyReadModel
            {
                ResourceRowId = resourceRowId,
                PropertyKey = "enablePublicNetworkAccess",
                PropertyValue = "false",
            });
        }

        return new AzureInventorySnapshotDetailReadModel
        {
            Header = new AzureInventorySnapshotRecord
            {
                SnapshotId = snapshotId,
                TenantId = TenantId,
                WorkspaceId = WorkspaceId,
                ProjectId = ProjectId,
                PackageId = Guid.NewGuid(),
                SubscriptionId = "sub",
                CapturedUtc = capturedUtc,
                CaptureStatus = AzureInventoryCaptureStatus.Succeeded,
            },
            Resources = present ? [resource] : [],
            Properties = properties,
            Tags = [],
            Relationships = [],
            RoleAssignments = [],
            Diagnostics = [],
        };
    }

    private sealed class InMemoryRemediationInstanceRepository : IRemediationInstanceRepository
    {
        internal Action<IDbConnection?, IDbTransaction?>? OnEnlistedApprovalCommit { get; set; }

        internal Action<IDbConnection?, IDbTransaction?>? OnEnlistedScopedUpdate { get; set; }
        public List<RemediationInstanceRecord> Instances { get; } = [];

        public List<RemediationEvidenceRecord> Evidence { get; } = [];

        public Action? BeforeApprovalCommit { get; set; }

        public bool FailApprovalEvidenceInsert { get; set; }

        public Task InsertInstanceAsync(RemediationInstanceRecord instance, CancellationToken cancellationToken = default)
        {
            Instances.Add(instance);
            return Task.CompletedTask;
        }

        public Task UpdateInstanceInScopeAsync(
            ProjectScopeKey scope,
            RemediationInstanceMutation mutation,
            CancellationToken cancellationToken = default,
            System.Data.IDbConnection? connection = null,
            System.Data.IDbTransaction? transaction = null)
        {
            cancellationToken.ThrowIfCancellationRequested();
            OnEnlistedScopedUpdate?.Invoke(connection, transaction);
            int index = Instances.FindIndex(row =>
                row.InstanceId == mutation.InstanceId
                && scope.Matches(row.TenantId, row.WorkspaceId, row.ProjectId));
            if (index < 0)
                throw new InvalidOperationException("Scoped remediation instance was not found.");
            RemediationInstanceRecord current = Instances[index];
            // Existing legacy fixtures with no persisted token still model
            // non-SQL behavior. SQL-mode fixtures enforce CAS and advance it.
            if (current.RowVersion is { Length: 8 }
                && (mutation.ExpectedRowVersion is not { Length: 8 }
                    || !current.RowVersion.SequenceEqual(mutation.ExpectedRowVersion)))
                throw new InvalidOperationException("Stale scoped remediation rowversion.");
            Instances[index] = mutation.ApplyTo(
                current, current.RowVersion is { Length: 8 } ? NextRowVersion(current.RowVersion) : null);
            return Task.CompletedTask;
        }


        public Task CommitApprovalInScopeAsync(
            ProjectScopeKey scope,
            RemediationInstanceMutation mutation,
            RemediationEvidenceRecord evidence,
            CancellationToken cancellationToken = default,
            System.Data.IDbConnection? connection = null,
            System.Data.IDbTransaction? transaction = null)
        {
            cancellationToken.ThrowIfCancellationRequested();
            OnEnlistedApprovalCommit?.Invoke(connection, transaction);
            BeforeApprovalCommit?.Invoke();
            int index = Instances.FindIndex(row => row.InstanceId == mutation.InstanceId
                && scope.Matches(row.TenantId, row.WorkspaceId, row.ProjectId));
            if (index < 0 || mutation.ExpectedRowVersion is not { Length: 8 }
                || evidence.InstanceId != mutation.InstanceId || evidence.TenantId != scope.TenantId
                || evidence.Phase != RemediationEvidencePhase.Approval
                || mutation.Status != RemediationInstanceStatus.Approved
                || mutation.ApprovedByActorKey != evidence.ActorKey
                || mutation.ApprovedUtc != evidence.CreatedUtc)
                throw new InvalidOperationException("Approval evidence is not scoped to the instance.");

            RemediationInstanceRecord current = Instances[index];
            if (current.Status != RemediationInstanceStatus.PreflightPassed
                || current.RowVersion is null
                || !current.RowVersion.SequenceEqual(mutation.ExpectedRowVersion)
                || current.PreflightSnapshotId is null
                || string.IsNullOrWhiteSpace(current.PreflightResultJson)
                || string.Equals(current.CreatedByActorKey, mutation.ApprovedByActorKey,
                    StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Approval is stale or not authorized.");

            // This fixture models one transaction: a failed evidence insert
            // must leave the prior instance status and approval unchanged.
            if (FailApprovalEvidenceInsert)
                throw new InvalidOperationException("Approval evidence insert failed.");

            Instances[index] = mutation.ApplyTo(current);
            Evidence.Add(evidence);
            return Task.CompletedTask;
        }

        public Task CommitVerificationInScopeAsync(
            ProjectScopeKey scope,
            RemediationInstanceMutation mutation,
            RemediationEvidenceRecord evidence,
            CancellationToken cancellationToken = default)
        {
            int index = Instances.FindIndex(row =>
                row.InstanceId == mutation.InstanceId
                && scope.Matches(row.TenantId, row.WorkspaceId, row.ProjectId));
            if (index < 0 || evidence.InstanceId != mutation.InstanceId || evidence.TenantId != scope.TenantId)
                throw new InvalidOperationException("Scoped verification mismatch.");

            RemediationInstanceRecord current = Instances[index];
            if (current.RowVersion is { Length: 8 }
                && (mutation.ExpectedRowVersion is not { Length: 8 }
                    || !current.RowVersion.SequenceEqual(mutation.ExpectedRowVersion)))
                throw new InvalidOperationException("Stale scoped verification rowversion.");
            RemediationInstanceRecord updated = mutation.ApplyTo(
                current, current.RowVersion is { Length: 8 } ? NextRowVersion(current.RowVersion) : null);
            Instances[index] = updated;
            Evidence.Add(evidence);
            return Task.CompletedTask;
        }

        private static byte[] NextRowVersion(byte[] token)
        {
            byte[] next = token.ToArray();
            for (int index = next.Length - 1; index >= 0; index--)
            {
                if (++next[index] != 0)
                    break;
            }
            return next;
        }

        public Task<RemediationInstanceRecord?> TryGetByIdAsync(
            Guid tenantId,
            Guid instanceId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Instances.FirstOrDefault(row => row.TenantId == tenantId && row.InstanceId == instanceId));

        public Task InsertEvidenceAsync(RemediationEvidenceRecord evidence, CancellationToken cancellationToken = default)
        {
            Evidence.Add(evidence);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<RemediationEvidenceRecord>> ListEvidenceByInstanceAsync(
            Guid tenantId,
            Guid instanceId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<RemediationEvidenceRecord>>(
                Evidence.Where(row => row.TenantId == tenantId && row.InstanceId == instanceId).ToList());

        public Task<IReadOnlyList<RemediationInstanceRecord>> ListByTenantAsync(
            Guid tenantId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<RemediationInstanceRecord>>(
                Instances.Where(row => row.TenantId == tenantId).ToList());

        public Task<(IReadOnlyList<RemediationInstanceRecord> Items, int TotalCount)> ListByCloudResourceIdPagedAsync(
            Guid tenantId,
            Guid cloudResourceId,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<(IReadOnlyList<RemediationInstanceRecord> Items, int TotalCount)>(([], 0));

        public Task<IReadOnlyList<RemediationInstanceRecord>> ListByFindingIdAsync(
            Guid tenantId,
            Guid findingId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<RemediationInstanceRecord>>([]);
    }

    private sealed class InMemoryRemediationPatternMatchRepository : IRemediationPatternMatchRepository
    {
        public RemediationPatternMatchResultRecord? ActiveMatch
        {
            get;
            set;
        }

        public Task DeactivateMatchesForFindingAsync(
            Guid tenantId,
            Guid findingId,
            CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task InsertMatchResultAsync(
            RemediationPatternMatchResultRecord matchResult,
            CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task InsertConflictAsync(
            RemediationPatternMatchConflictRecord conflict,
            CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<RemediationPatternMatchResultRecord?> TryGetActiveMatchAsync(
            Guid tenantId,
            Guid findingId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(ActiveMatch);

        public Task<IReadOnlyList<RemediationPatternMatchResultRecord>> ListActiveMatchesForOpenFindingsInScopeAsync(
            ProjectScopeKey scope,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<RemediationPatternMatchResultRecord>>(
                ActiveMatch is null ? [] : [ActiveMatch]);

        public Task<IReadOnlyList<RemediationPatternMatchResultRecord>> ListByFindingAsync(
            Guid tenantId,
            Guid findingId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<RemediationPatternMatchResultRecord>>([]);

        public Task<IReadOnlyList<RemediationPatternMatchConflictRecord>> ListConflictsByFindingAsync(
            Guid tenantId,
            Guid findingId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<RemediationPatternMatchConflictRecord>>([]);
    }

    private sealed class InMemoryRemediationPatternRepository : IRemediationPatternRepository
    {
        public List<RemediationPatternVersionRecord> Versions { get; } = [];

        public Task InsertDraftWithVersionAsync(
            RemediationPatternRecord pattern,
            RemediationPatternVersionRecord firstVersion,
            CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task InsertVersionAsync(RemediationPatternVersionRecord version, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task UpdateVersionAsync(RemediationPatternVersionRecord version, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task UpdatePatternAsync(RemediationPatternRecord pattern, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<RemediationPatternRecord?> TryGetPatternByIdAsync(
            Guid tenantId,
            Guid patternId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<RemediationPatternRecord?>(null);

        public Task<RemediationPatternRecord?> TryGetPatternByKeyAsync(
            Guid tenantId,
            string patternKey,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<RemediationPatternRecord?>(null);

        public Task<RemediationPatternVersionRecord?> TryGetVersionAsync(
            Guid tenantId,
            Guid patternId,
            string version,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Versions.FirstOrDefault(row =>
                row.TenantId == tenantId && row.PatternId == patternId && row.Version == version));

        public Task<IReadOnlyList<RemediationPatternRecord>> ListPatternsAsync(
            Guid tenantId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<RemediationPatternRecord>>([]);

        public Task<IReadOnlyList<RemediationPatternVersionRecord>> ListVersionsByPatternAsync(
            Guid tenantId,
            Guid patternId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<RemediationPatternVersionRecord>>([]);

        public Task<IReadOnlyList<RemediationPatternApprovedVersionRecord>> ListApprovedVersionsForTenantAsync(
            Guid tenantId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<RemediationPatternApprovedVersionRecord>>([]);
    }

    private sealed class InMemoryOperationalSecurityExceptionRepository : IOperationalSecurityExceptionRepository
    {
        public bool HasActiveException
        {
            get;
            set;
        }

        public Task InsertAsync(
            OperationalSecurityExceptionRecord record,
            CancellationToken cancellationToken = default,
            System.Data.IDbConnection? connection = null,
            System.Data.IDbTransaction? transaction = null) =>
            Task.CompletedTask;

        public Task<OperationalSecurityExceptionRecord?> TryGetByIdAsync(
            Guid tenantId,
            Guid exceptionId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<OperationalSecurityExceptionRecord?>(null);

        public Task<IReadOnlyList<OperationalSecurityExceptionRecord>> ListByTenantAsync(
            Guid tenantId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<OperationalSecurityExceptionRecord>>([]);

        public Task<IReadOnlyList<OperationalSecurityExceptionRecord>> MarkExpiredAsync(
            Guid tenantId,
            DateTime asOfUtc,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<OperationalSecurityExceptionRecord>>([]);

        public Task MarkExpiryProcessedAsync(
            Guid tenantId,
            Guid exceptionId,
            DateTime processedUtc,
            CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task RevokeAsync(
            Guid tenantId,
            Guid exceptionId,
            string revokedByActorKey,
            DateTime revokedUtc,
            CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<bool> HasActiveExceptionForFindingAsync(
            Guid tenantId,
            Guid findingId,
            DateTime asOfUtc,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(HasActiveException);
    }

    private sealed class InMemorySnapshotRepository : IAzureInventorySnapshotRepository
    {
        public Dictionary<Guid, AzureInventorySnapshotDetailReadModel> Snapshots { get; } = [];

        public Task InsertHeaderAsync(AzureInventorySnapshotRecord record, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<AzureInventorySnapshotRecord?> TryGetByPackageIdAsync(
            ScopeContext scope,
            Guid packageId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<AzureInventorySnapshotRecord?>(null);

        public Task<AzureInventorySnapshotRecord?> TryGetBySnapshotIdAsync(
            ScopeContext scope,
            Guid snapshotId,
            CancellationToken cancellationToken = default)
        {
            if (Snapshots.TryGetValue(snapshotId, out AzureInventorySnapshotDetailReadModel? snapshot))
                return Task.FromResult<AzureInventorySnapshotRecord?>(snapshot.Header);

            return Task.FromResult<AzureInventorySnapshotRecord?>(null);
        }

        public Task<AzureInventorySnapshotDetailReadModel?> TryGetCanonicalSnapshotDetailAsync(
            ScopeContext scope,
            Guid snapshotId,
            CancellationToken cancellationToken = default) =>
            TryGetSnapshotDetailAsync(scope, snapshotId, cancellationToken);

        public Task<AzureInventorySnapshotDetailReadModel?> TryGetSnapshotDetailAsync(
            ScopeContext scope,
            Guid snapshotId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Snapshots.TryGetValue(snapshotId, out AzureInventorySnapshotDetailReadModel? snapshot) ? snapshot : null);

        public Task MaterializeSnapshotAsync(
            ScopeContext scope,
            Guid snapshotId,
            AzureInventorySnapshotMaterializeWriteRequest writeRequest,
            CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<Guid?> TryGetPriorMaterializedSnapshotIdAsync(
            ScopeContext scope,
            string subscriptionId,
            Guid newerSnapshotId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<Guid?>(null);

        public Task<(IReadOnlyList<AzureInventorySnapshotRecord> Items, int TotalCount)> ListSnapshotsAsync(
            ScopeContext scope,
            int page,
            int pageSize,
            string? subscriptionId,
            CancellationToken cancellationToken = default)
        {
            var headers = Snapshots.Values.Select(snapshot => snapshot.Header)
                .Where(h => h.TenantId == scope.TenantId && h.WorkspaceId == scope.WorkspaceId && h.ProjectId == scope.ProjectId
                    && (subscriptionId is null || h.SubscriptionId == subscriptionId))
                .OrderByDescending(h => h.CapturedUtc ?? h.CreatedUtc)
                .ToArray();
            return Task.FromResult<(IReadOnlyList<AzureInventorySnapshotRecord>, int)>(
                (headers.Skip((page - 1) * pageSize).Take(pageSize).ToArray(), headers.Length));
        }

        public Task<(IReadOnlyList<AzureInventoryResourceRecord> Items, int TotalCount)?> ListResourcesBySnapshotIdPagedAsync(
            ScopeContext scope,
            Guid snapshotId,
            int page,
            int pageSize,
            Guid? cloudResourceId = null,
            CancellationToken cancellationToken = default)
        {
            if (!Snapshots.TryGetValue(snapshotId, out AzureInventorySnapshotDetailReadModel? snapshot))
                return Task.FromResult<(IReadOnlyList<AzureInventoryResourceRecord>, int)?>(null);

            IEnumerable<AzureInventoryResourceRecord> resources = snapshot.Resources;

            if (cloudResourceId is Guid resourceId && resourceId != Guid.Empty)
                resources = resources.Where(item => item.CloudResourceId == resourceId);

            IReadOnlyList<AzureInventoryResourceRecord> items = resources.Take(pageSize).ToList();

            return Task.FromResult<(IReadOnlyList<AzureInventoryResourceRecord>, int)?>((items, items.Count));
        }

        public Task<IReadOnlyList<AzureInventoryResourcePropertyReadModel>> ListResourcePropertiesByResourceRowIdAsync(
            ScopeContext scope,
            Guid snapshotId,
            Guid resourceRowId,
            CancellationToken cancellationToken = default)
        {
            if (!Snapshots.TryGetValue(snapshotId, out AzureInventorySnapshotDetailReadModel? snapshot))
                return Task.FromResult<IReadOnlyList<AzureInventoryResourcePropertyReadModel>>([]);

            return Task.FromResult<IReadOnlyList<AzureInventoryResourcePropertyReadModel>>(
                snapshot.Properties.Where(item => item.ResourceRowId == resourceRowId).ToList());
        }

        public Task<AzureInventorySnapshotDeleteResult> TryDeleteSnapshotAsync(
            ScopeContext scope,
            Guid snapshotId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new AzureInventorySnapshotDeleteResult
            {
                Outcome = AzureInventorySnapshotDeleteOutcome.NotFound,
            });
    }

    private sealed class PassingVerifyHarness
    {
        public required InMemoryRemediationInstanceRepository Instances
        {
            get;
            init;
        }

        public required InMemorySnapshotRepository Snapshots
        {
            get;
            init;
        }

        public required InMemoryVerifiedRemediationControlAssociationRepository Associations
        {
            get;
            init;
        }

        public required RemediationInstanceService Service
        {
            get;
            init;
        }

        public required Guid InstanceId
        {
            get;
            init;
        }

        public required Guid ResourceRowId
        {
            get;
            init;
        }
    }

    private sealed class ThrowingAssociationRepository : IVerifiedRemediationControlAssociationRepository
    {
        public Task<VerifiedRemediationControlAssociationRecord> UpsertAsync(
            ProjectScopeKey scope,
            VerifiedRemediationControlAssociationRecord record,
            CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("association store unavailable");

        public Task<VerifiedRemediationControlAssociationRecord?> TryGetAsync(
            ProjectScopeKey scope,
            Guid associationId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<VerifiedRemediationControlAssociationRecord?>(null);

        public Task<IReadOnlyList<VerifiedRemediationControlAssociationRecord>> ListByInstanceAsync(
            ProjectScopeKey scope,
            Guid instanceId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<VerifiedRemediationControlAssociationRecord>>([]);

        public Task<IReadOnlyList<VerifiedRemediationControlAssociationRecord>> ListByControlAndVerificationSnapshotIdsAsync(
            ProjectScopeKey scope,
            Guid controlId,
            IReadOnlyList<Guid> verificationSnapshotIds,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<VerifiedRemediationControlAssociationRecord>>([]);
    }

    private sealed class BlockingSecondOrderPlanningSource(ProjectScopeKey scope, ReviewedSecondOrderPlanningInput input)
        : IReviewedSecondOrderPlanningSource
    {
        public Task<ReviewedSecondOrderPlanningInput?> ReadAsync(ProjectScopeKey requested, CancellationToken cancellationToken) =>
            Task.FromResult<ReviewedSecondOrderPlanningInput?>(requested == scope ? input : null);
    }
}
