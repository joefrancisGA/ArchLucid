using ArchLucid.Application.InfraEvidence.PilotIngress;
using ArchLucid.Application.InfraEvidence.RemediationInstances;
using ArchLucid.Core.Audit;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.PilotIngress;
using ArchLucid.Core.Persistence.ApplicationPorts.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;
using Moq;

namespace ArchLucid.Application.Tests.InfraEvidence.PilotIngress;

/// <summary>FND-202: persisted verification outcomes gate CloseAsync and advisory ticket close.</summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
[Trait("FND", "202")]
public sealed class PilotIngressRemediationInstanceServiceCloseTests
{
    private static readonly Guid TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly Guid InstanceId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly Guid FindingId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");
    private static readonly Guid SnapshotId = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff");
    private static readonly DateTime VerifiedUtc = new(2026, 12, 10, 22, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task CloseAsync_fails_and_skips_advisory_close_when_pilot_decision_denies()
    {
        byte[] payloadHash = Enumerable.Repeat((byte)9, 32).ToArray();
        PilotTicketClosureDecisionV1 denied = new()
        {
            FindingId = FindingId,
            InstanceId = InstanceId,
            AutomaticClosureAllowed = false,
            DenialCode = PilotTicketClosureDenialCodes.ProofDifferentIngressPath,
            OperatorMessage = "Proof is for a different ingress path.",
            DecidedUtc = VerifiedUtc,
        };

        string verificationJson = PilotIngressVerificationResultJson.Augment(
            System.Text.Json.JsonSerializer.Serialize(new
            {
                passed = true,
                advisoryFindingPayloadHash = Convert.ToHexString(payloadHash),
            }),
            pathAnalysisEvidence: null,
            denied);

        Mock<IOperationalSecurityFindingRepository> findingRepository = new(MockBehavior.Strict);
        findingRepository
            .Setup(repository => repository.TryGetByIdInScopeAsync(It.IsAny<ProjectScopeKey>(), FindingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OperationalSecurityFindingRecord
            {
                FindingId = FindingId,
                TenantId = TenantId,
                WorkspaceId = WorkspaceId,
                ProjectId = ProjectId,
                PayloadHashSha256 = payloadHash,
                Status = OperationalSecurityFindingStatus.Open,
            });

        RemediationInstanceServiceHarness harness = RemediationInstanceServiceHarness.CreateVerified(
            verificationJson,
            findingRepository.Object);

        RemediationInstanceOperationResult result = await harness.Service.CloseAsync(
            harness.Scope,
            InstanceId,
            "closer");

        result.Succeeded.Should().BeFalse();
        result.ErrorMessage.Should().Contain("different ingress path");
        findingRepository.Verify(
            repository => repository.TryCloseVerifiedAdvisoryInScopeAsync(
                It.IsAny<ProjectScopeKey>(),
                It.IsAny<OperationalSecurityFindingRecord>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CloseAsync_succeeds_when_pilot_decision_allows_automatic_closure()
    {
        byte[] payloadHash = Enumerable.Repeat((byte)8, 32).ToArray();
        PilotTicketClosureDecisionV1 allowed = new()
        {
            FindingId = FindingId,
            InstanceId = InstanceId,
            AutomaticClosureAllowed = true,
            AcceptedEvidenceReferences = ["security-evidence-path:test"],
            DecidedUtc = VerifiedUtc,
        };

        string verificationJson = PilotIngressVerificationResultJson.Augment(
            System.Text.Json.JsonSerializer.Serialize(new
            {
                passed = true,
                advisoryFindingPayloadHash = Convert.ToHexString(payloadHash),
                verificationCapturedUtc = VerifiedUtc.AddMinutes(-1),
            }),
            pathAnalysisEvidence: null,
            allowed);

        OperationalSecurityFindingRecord finding = new()
        {
            FindingId = FindingId,
            TenantId = TenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
            PayloadHashSha256 = payloadHash,
            Status = OperationalSecurityFindingStatus.Open,
        };

        Mock<IOperationalSecurityFindingRepository> findingRepository = new();
        findingRepository
            .Setup(repository => repository.TryGetByIdInScopeAsync(It.IsAny<ProjectScopeKey>(), FindingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(finding);
        findingRepository
            .Setup(repository => repository.TryCloseVerifiedAdvisoryInScopeAsync(
                It.IsAny<ProjectScopeKey>(),
                finding,
                InstanceId,
                SnapshotId,
                It.IsAny<DateTime>(),
                VerifiedUtc,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        RemediationInstanceServiceHarness harness = RemediationInstanceServiceHarness.CreateVerified(
            verificationJson,
            findingRepository.Object);

        RemediationInstanceOperationResult result = await harness.Service.CloseAsync(
            harness.Scope,
            InstanceId,
            "closer");

        result.Succeeded.Should().BeTrue();
        result.Status.Should().Be(RemediationInstanceStatus.Closed);
        harness.InstanceRepository.Instances.Single(instance => instance.InstanceId == InstanceId).Status
            .Should().Be(RemediationInstanceStatus.Closed);
    }

    private sealed class RemediationInstanceServiceHarness
    {
        public required ScopeContext Scope
        {
            get;
            init;
        }

        public required PilotIngressInMemoryRemediationInstanceRepository InstanceRepository
        {
            get;
            init;
        }

        public required RemediationInstanceService Service
        {
            get;
            init;
        }

        public static RemediationInstanceServiceHarness CreateVerified(
            string verificationResultJson,
            IOperationalSecurityFindingRepository findingRepository)
        {
            PilotIngressInMemoryRemediationInstanceRepository instanceRepository = new();
            instanceRepository.Instances.Add(new RemediationInstanceRecord
            {
                InstanceId = InstanceId,
                TenantId = TenantId,
                WorkspaceId = WorkspaceId,
                ProjectId = ProjectId,
                FindingId = FindingId,
                PatternId = Guid.NewGuid(),
                PatternVersionId = Guid.NewGuid(),
                PatternKey = "pilot.ingress",
                FrozenPatternVersion = "1.0.0",
                AutomationLevel = RemediationAutomationLevel.Guided,
                Status = RemediationInstanceStatus.Verified,
                CloudResourceId = Guid.NewGuid(),
                VerificationSnapshotId = SnapshotId,
                VerificationResultJson = verificationResultJson,
                VerifiedUtc = VerifiedUtc,
                CreatedByActorKey = "author",
                CreatedUtc = VerifiedUtc.AddHours(-1),
                UpdatedUtc = VerifiedUtc,
            });

            RemediationInstanceService service = new(
                new ProjectScopedRemediationInstanceRepositoryAdapter(instanceRepository),
                Mock.Of<IRemediationPatternMatchRepository>(),
                Mock.Of<IRemediationPatternRepository>(),
                Mock.Of<IOperationalSecurityExceptionRepository>(),
                Mock.Of<IAzureInventorySnapshotRepository>(),
                Mock.Of<IAdvisoryTerraformRepresentationService>(),
                Mock.Of<IAuditService>(),
                new ProjectScopedOperationalSecurityFindingRepositoryAdapter(findingRepository),
                Mock.Of<IRemediationPathNarrativeBuilder>(),
                Mock.Of<ISecurityEvidencePathRepository>(),
                Mock.Of<IAuditManualEvidenceRepository>(),
                Mock.Of<IAuthorityQueryService>(),
                Mock.Of<IManifestHashService>(),
                Mock.Of<IVerifiedRemediationControlAssociationRepository>());

            return new RemediationInstanceServiceHarness
            {
                Scope = new ScopeContext { TenantId = TenantId, WorkspaceId = WorkspaceId, ProjectId = ProjectId },
                InstanceRepository = instanceRepository,
                Service = service,
            };
        }
    }

    private sealed class PilotIngressInMemoryRemediationInstanceRepository : IRemediationInstanceRepository
    {
        public List<RemediationInstanceRecord> Instances { get; } = [];

        public Task UpdateInstanceInScopeAsync(
            ProjectScopeKey scope,
            RemediationInstanceMutation mutation,
            CancellationToken cancellationToken = default,
            System.Data.IDbConnection? connection = null,
            System.Data.IDbTransaction? transaction = null)
        {
            int index = Instances.FindIndex(row =>
                row.InstanceId == mutation.InstanceId
                && scope.Matches(row.TenantId, row.WorkspaceId, row.ProjectId));

            if (index < 0)
                throw new InvalidOperationException("Scoped remediation instance was not found.");

            Instances[index] = mutation.ApplyTo(Instances[index]);
            return Task.CompletedTask;
        }

        public Task<RemediationInstanceRecord?> TryGetByIdAsync(
            Guid tenantId,
            Guid instanceId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Instances.FirstOrDefault(item => item.TenantId == tenantId && item.InstanceId == instanceId));

        public Task InsertInstanceAsync(RemediationInstanceRecord instance, CancellationToken cancellationToken = default)
        {
            Instances.Add(instance);
            return Task.CompletedTask;
        }

        public Task InsertEvidenceAsync(RemediationEvidenceRecord evidence, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<IReadOnlyList<RemediationEvidenceRecord>> ListEvidenceByInstanceAsync(
            Guid tenantId,
            Guid instanceId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<RemediationEvidenceRecord>>([]);

        public Task<IReadOnlyList<RemediationInstanceRecord>> ListByTenantAsync(
            Guid tenantId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<RemediationInstanceRecord>>(Instances.Where(item => item.TenantId == tenantId).ToList());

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
}