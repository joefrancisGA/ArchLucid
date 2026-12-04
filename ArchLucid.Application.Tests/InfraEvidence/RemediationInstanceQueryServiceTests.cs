using System.Net.Http.Json;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;

using ArchLucid.Application.InfraEvidence.RemediationInstances;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Pagination;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

using ArchLucid.Decisioning.Interfaces;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class RemediationInstanceQueryServiceTests
{
    private static readonly ScopeContext Scope = new()
    {
        TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
        ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
    };

    private static readonly Guid CloudResourceId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly Guid FindingId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");

    [Fact]
    public async Task ListInstancesAsync_without_filter_uses_project_scope()
    {
        Mock<IRemediationInstanceRepository> repository = new();
        repository
            .Setup(repo => repo.ListByScopeAsync(
                It.Is<ProjectScopeKey>(scope =>
                    scope.TenantId == Scope.TenantId
                    && scope.WorkspaceId == Scope.WorkspaceId
                    && scope.ProjectId == Scope.ProjectId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([CreateInstance(Guid.Parse("11111111-1111-1111-1111-111111111111"), null)]);

        RemediationInstanceQueryService service = CreateService(repository.Object);

        IReadOnlyList<RemediationInstanceSummary> instances =
            await service.ListInstancesAsync(Scope, cloudResourceId: null, findingId: null, CancellationToken.None);

        instances.Should().ContainSingle();
        repository.Verify(
            repo => repo.ListByScopeAsync(
                It.Is<ProjectScopeKey>(scope =>
                    scope.TenantId == Scope.TenantId
                    && scope.WorkspaceId == Scope.WorkspaceId
                    && scope.ProjectId == Scope.ProjectId),
                It.IsAny<CancellationToken>()),
            Times.Once);
        repository.Verify(
            repo => repo.ListByCloudResourceIdPagedInScopeAsync(
                It.IsAny<ProjectScopeKey>(),
                It.IsAny<Guid>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ListInstancesAsync_with_cloudResourceId_uses_resource_scoped_query()
    {
        Mock<IRemediationInstanceRepository> repository = new();
        repository
            .Setup(repo => repo.ListByCloudResourceIdPagedInScopeAsync(
                It.Is<ProjectScopeKey>(scope => scope.TenantId == Scope.TenantId && scope.WorkspaceId == Scope.WorkspaceId && scope.ProjectId == Scope.ProjectId),
                CloudResourceId,
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(([CreateInstance(Guid.Parse("22222222-2222-2222-2222-222222222222"), CloudResourceId)], 1));

        RemediationInstanceQueryService service = CreateService(repository.Object);

        IReadOnlyList<RemediationInstanceSummary> instances =
            await service.ListInstancesAsync(Scope, CloudResourceId, findingId: null, CancellationToken.None);

        instances.Should().ContainSingle();
        instances[0].CloudResourceId.Should().Be(CloudResourceId);
        repository.Verify(
            repo => repo.ListByScopeAsync(It.IsAny<ProjectScopeKey>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ListInstancesAsync_with_cloudResourceId_returns_records_beyond_the_first_page()
    {
        const int pageSize = PaginationDefaults.MaxPageSize;
        RemediationInstanceRecord[] firstPage = Enumerable.Range(0, pageSize)
            .Select(_ => CreateInstance(Guid.NewGuid(), CloudResourceId))
            .ToArray();
        RemediationInstanceRecord finalItem = CreateInstance(Guid.NewGuid(), CloudResourceId);
        Mock<IRemediationInstanceRepository> repository = new();
        repository
            .Setup(repo => repo.ListByCloudResourceIdPagedInScopeAsync(
                Scope.ToProjectScopeKey(), CloudResourceId, 1, pageSize, It.IsAny<CancellationToken>()))
            .ReturnsAsync((firstPage, pageSize + 1));
        repository
            .Setup(repo => repo.ListByCloudResourceIdPagedInScopeAsync(
                Scope.ToProjectScopeKey(), CloudResourceId, 2, pageSize, It.IsAny<CancellationToken>()))
            .ReturnsAsync(([finalItem], pageSize + 1));

        RemediationInstanceQueryService service = CreateService(repository.Object);

        IReadOnlyList<RemediationInstanceSummary> instances =
            await service.ListInstancesAsync(Scope, CloudResourceId, findingId: null, CancellationToken.None);

        instances.Should().HaveCount(pageSize + 1);
        instances.Should().Contain(item => item.InstanceId == finalItem.InstanceId);
    }

    [Fact]
    public async Task ListInstancesAsync_with_findingId_uses_finding_scoped_query()
    {
        Mock<IRemediationInstanceRepository> repository = new();
        repository
            .Setup(repo => repo.ListByFindingIdInScopeAsync(It.Is<ProjectScopeKey>(scope => scope.TenantId == Scope.TenantId && scope.WorkspaceId == Scope.WorkspaceId && scope.ProjectId == Scope.ProjectId), FindingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([CreateInstance(Guid.Parse("33333333-3333-3333-3333-333333333333"), CloudResourceId, FindingId)]);

        RemediationInstanceQueryService service = CreateService(repository.Object);

        IReadOnlyList<RemediationInstanceSummary> instances =
            await service.ListInstancesAsync(Scope, cloudResourceId: CloudResourceId, findingId: FindingId, CancellationToken.None);

        instances.Should().ContainSingle();
        instances[0].FindingId.Should().Be(FindingId);
        repository.Verify(
            repo => repo.ListByFindingIdInScopeAsync(It.Is<ProjectScopeKey>(scope => scope.TenantId == Scope.TenantId && scope.WorkspaceId == Scope.WorkspaceId && scope.ProjectId == Scope.ProjectId), FindingId, It.IsAny<CancellationToken>()),
            Times.Once);
        repository.Verify(
            repo => repo.ListByCloudResourceIdPagedInScopeAsync(
                It.IsAny<ProjectScopeKey>(),
                It.IsAny<Guid>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ListInstancesAsync_batches_scoped_audit_link_reads_and_still_checks_local_seals(bool hasScopedLink)
    {
        Guid sharedFindingId = Guid.Parse("77777777-7777-7777-7777-777777777777");
        Guid assessmentId = Guid.NewGuid();
        Guid runId = Guid.NewGuid();
        ProjectScopeKey projectScope = Scope.ToProjectScopeKey();
        using CancellationTokenSource cancellation = new();
        CancellationToken token = cancellation.Token;
        Mock<IRemediationInstanceRepository> repository = new();
        repository
            .Setup(repo => repo.ListByScopeAsync(It.IsAny<ProjectScopeKey>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                CreateInstance(Guid.Parse("11111111-1111-1111-1111-111111111111"), CloudResourceId, sharedFindingId),
                CreateInstance(Guid.Parse("22222222-2222-2222-2222-222222222222"), CloudResourceId, sharedFindingId),
            ]);

        Mock<IOperationalSecurityFindingRepository> findingRepository = new(MockBehavior.Strict);
        findingRepository
            .Setup(repo => repo.ListByIdsInScopeAsync(
                projectScope,
                It.Is<IReadOnlyList<Guid>>(ids => ids.Count == 1 && ids[0] == sharedFindingId),
                token))
            .ReturnsAsync([new OperationalSecurityFindingRecord { FindingId = sharedFindingId, AssessmentId = assessmentId }]);
        Mock<IAuditManualEvidenceRepository> links = new(MockBehavior.Strict);
        links.Setup(repo => repo.ListArchitectureLinksByAssessmentIdsInScopeAsync(
                projectScope, It.Is<IReadOnlyList<Guid>>(ids => ids.Count == 1 && ids[0] == assessmentId), token))
            .ReturnsAsync(hasScopedLink
                ? [new AuditArchitectureEvidenceLinkRecord { AssessmentId = assessmentId, RunId = runId }]
                : []);
        Mock<IAuthorityQueryService> authority = new(MockBehavior.Strict);
        if (hasScopedLink)
        {
            authority.Setup(service => service.ListRunManifestCompareSlicesAsync(
                    Scope, It.Is<IReadOnlyList<Guid>>(ids => ids.Count == 1 && ids[0] == runId), token))
                .ReturnsAsync([])
                .Verifiable();
        }

        RemediationInstanceQueryService service = CreateService(
            repository.Object,
            findingRepository: findingRepository.Object,
            links: links.Object,
            authority: authority.Object);

        if (hasScopedLink)
        {
            Func<Task> list = () => service.ListInstancesAsync(Scope, cloudResourceId: null, findingId: null, token);
            await list.Should().ThrowAsync<ConflictException>().WithMessage("*committed golden manifest is missing*");
        }
        else
        {
            (await service.ListInstancesAsync(Scope, cloudResourceId: null, findingId: null, token))
                .Should().HaveCount(2);
        }

        authority.Verify();
        authority.VerifyNoOtherCalls();
        links.Verify(repo => repo.ListArchitectureLinksByAssessmentIdsInScopeAsync(
            projectScope, It.IsAny<IReadOnlyList<Guid>>(), token), Times.Once);
        links.VerifyNoOtherCalls();
        findingRepository.Verify(
            repo => repo.ListByIdsInScopeAsync(
                projectScope,
                It.IsAny<IReadOnlyList<Guid>>(),
                token),
            Times.Once);
        findingRepository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ListInstancesAsync_with_findingId_and_cloudResourceId_excludes_other_resources()
    {
        Guid otherResourceId = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff");
        Mock<IRemediationInstanceRepository> repository = new();
        repository
            .Setup(repo => repo.ListByFindingIdInScopeAsync(It.Is<ProjectScopeKey>(scope => scope.TenantId == Scope.TenantId && scope.WorkspaceId == Scope.WorkspaceId && scope.ProjectId == Scope.ProjectId), FindingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([CreateInstance(Guid.Parse("33333333-3333-3333-3333-333333333333"), otherResourceId, FindingId)]);

        RemediationInstanceQueryService service = CreateService(repository.Object);

        IReadOnlyList<RemediationInstanceSummary> instances =
            await service.ListInstancesAsync(Scope, cloudResourceId: CloudResourceId, findingId: FindingId, CancellationToken.None);

        instances.Should().BeEmpty();
    }

    [Fact]
    public async Task Instance_detail_reads_advice_using_the_stored_target_and_frozen_pattern()
    {
        Guid id = Guid.NewGuid();
        const string recommendation = "Review the proposed action.";
        var instance = CreateInstance(id, CloudResourceId, pathNarrative: RemediationPathNarrativeJson.Serialize(new()
        {
            RecommendedChange = recommendation,
        }));
        var scope = Scope.ToProjectScopeKey();
        using var budget = new CancellationTokenSource();
        var repository = new Mock<IRemediationInstanceRepository>();
        repository.Setup(r => r.TryGetByIdInScopeAsync(scope, id, budget.Token)).ReturnsAsync(instance);
        repository.Setup(r => r.ListEvidenceByInstanceInScopeAsync(scope, id, budget.Token)).ReturnsAsync([]);
        var timing = new Mock<IRemediationTimingAdvisoryReader>(MockBehavior.Strict);
        timing.Setup(r => r.ReadAsync(scope, id, CloudResourceId, instance.PatternVersionId, recommendation, budget.Token))
            .ReturnsAsync(new RemediationTimingAdvisory(recommendation, "Open", "Expired", false));

        var detail = await CreateService(repository.Object, timingAdvice: timing.Object).TryGetInstanceAsync(Scope, id, budget.Token);
        Assert.NotNull(detail);
        Assert.Equal(recommendation, detail.Instance.PathNarrative?.RecommendedChange);
        Assert.Equal("Expired", detail.TimingAdvisory?.Rollback);
        Assert.False(detail.TimingAdvisory?.TimingAndRollbackReady);
        timing.VerifyAll();
    }

    [Theory]
    [InlineData(true, "unknown")]
    [InlineData(false, "stale")]
    public async Task Instance_detail_reports_a_newer_partial_or_different_deployment_without_changing_verified_status(
        bool partial, string expected)
    {
        Guid id = Guid.NewGuid(), verifiedSnapshot = Guid.NewGuid(), latestSnapshot = Guid.NewGuid(), row = Guid.NewGuid();
        string verified = new('a', 64), newer = new('b', 64);
        var recordedAt = new DateTime(2026, 12, 1, 1, 0, 0, DateTimeKind.Utc);
        const string subscription = "fixture-subscription";
        var instance = new RemediationInstanceRecord
        {
            InstanceId = id, TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId, ProjectId = Scope.ProjectId,
            FindingId = FindingId, CloudResourceId = CloudResourceId, Status = RemediationInstanceStatus.Verified,
            VerificationSnapshotId = verifiedSnapshot,
            VerificationResultJson = System.Text.Json.JsonSerializer.Serialize(new
            {
                passed = true, verificationSnapshotId = verifiedSnapshot, verifiedDeploymentArtifactSha256 = verified,
            }),
        };
        var repo = new Mock<IRemediationInstanceRepository>();
        repo.Setup(x => x.TryGetByIdInScopeAsync(Scope.ToProjectScopeKey(), id, It.IsAny<CancellationToken>())).ReturnsAsync(instance);
        repo.Setup(x => x.ListEvidenceByInstanceInScopeAsync(Scope.ToProjectScopeKey(), id, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var inventory = new Mock<IAzureInventorySnapshotRepository>(MockBehavior.Strict);
        inventory.Setup(x => x.TryGetBySnapshotIdAsync(Scope, verifiedSnapshot, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Header(verifiedSnapshot, recordedAt, false));
        inventory.Setup(x => x.ListSnapshotsAsync(Scope, 1, 2, subscription, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new AzureInventorySnapshotRecord[] { Header(latestSnapshot, recordedAt.AddHours(1), partial) }, 1));
        if (!partial)
        {
            inventory.Setup(x => x.ListResourcesAndPropertiesByCloudResourceIdsAsync(Scope, latestSnapshot,
                    It.Is<IReadOnlyList<Guid>>(ids => ids.Count == 1 && ids[0] == CloudResourceId), It.IsAny<CancellationToken>()))
                .ReturnsAsync((new AzureInventoryResourceRecord[] { new()
                {
                    TenantId = Scope.TenantId, SnapshotId = latestSnapshot, ResourceRowId = row,
                    CloudResourceId = CloudResourceId, SubscriptionId = subscription,
                } }, new AzureInventoryResourcePropertyReadModel[] { new()
                {
                    ResourceRowId = row, PropertyKey = AdvisoryRemediationEvidence.ObservedDeployedArtifactProperty,
                    PropertyValue = newer,
                } }));
        }

        // Mount the real application query on a disposable HTTP listener. This does
        // not mount the deployed application's host, authorization, or Azure adapter.
        var query = CreateService(repo.Object, inventory: inventory.Object);
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        await using var app = builder.Build();
        app.MapGet("/v1/infra-evidence/remediation-instances/{instanceId:guid}",
            (Guid instanceId, CancellationToken ct) => query.TryGetInstanceAsync(Scope, instanceId, ct));
        await app.StartAsync();
        var addresses = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!;
        using var client = new HttpClient { BaseAddress = new Uri(Assert.Single(addresses.Addresses)) };
        var result = Assert.IsType<RemediationInstanceDetail>(await client.GetFromJsonAsync<RemediationInstanceDetail>(
            $"/v1/infra-evidence/remediation-instances/{id:D}"));
        Assert.Equal(RemediationInstanceStatus.Verified, result.Instance.Status);
        Assert.Equal(verifiedSnapshot, result.Instance.VerificationSnapshotId);
        var proof = Assert.IsType<RemediationDeploymentProofReadback>(result.DeploymentProof);
        Assert.Equal(expected, proof.State);
        Assert.Equal(verified, proof.VerifiedArtifactSha256);
        Assert.Equal(partial ? null : newer, proof.ObservedArtifactSha256);
        inventory.VerifyAll();
        inventory.VerifyNoOtherCalls();

        AzureInventorySnapshotRecord Header(Guid snapshotId, DateTime capture, bool isPartial) => new()
        {
            TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId, ProjectId = Scope.ProjectId,
            SnapshotId = snapshotId, CapturedUtc = capture, SubscriptionId = subscription,
            CaptureStatus = isPartial ? AzureInventoryCaptureStatus.Partial : AzureInventoryCaptureStatus.Succeeded,
        };
    }

    private static RemediationInstanceQueryService CreateService(
        IRemediationInstanceRepository repository,
        IVerifiedRemediationControlAssociationRepository? associationRepository = null,
        IOperationalSecurityFindingRepository? findingRepository = null,
        IAuditManualEvidenceRepository? links = null,
        IAuthorityQueryService? authority = null,
        IRemediationTimingAdvisoryReader? timingAdvice = null,
        IAzureInventorySnapshotRepository? inventory = null)
    {
        Mock<IOperationalSecurityFindingRepository> findingRepositoryMock = new();
        findingRepositoryMock
            .Setup(repo => repo.ListByIdsInScopeAsync(
                It.IsAny<ProjectScopeKey>(),
                It.IsAny<IReadOnlyList<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        return new RemediationInstanceQueryService(
            new ProjectScopedRemediationInstanceRepositoryAdapter(repository),
            new ProjectScopedOperationalSecurityFindingRepositoryAdapter(
                findingRepository ?? findingRepositoryMock.Object),
            new Mock<IRemediationPatternMatchRepository>().Object,
            links ?? new Mock<IAuditManualEvidenceRepository>().Object,
            authority ?? new Mock<IAuthorityQueryService>().Object,
            new Mock<IManifestHashService>().Object,
            associationRepository ?? new InMemoryVerifiedRemediationControlAssociationRepository(),
            timingAdvice, inventory);
    }

    private static RemediationInstanceRecord CreateInstance(Guid instanceId, Guid? cloudResourceId, Guid? findingId = null,
        string? pathNarrative = null) =>
        new()
        {
            InstanceId = instanceId,
            TenantId = Scope.TenantId,
            WorkspaceId = Scope.WorkspaceId,
            ProjectId = Scope.ProjectId,
            FindingId = findingId ?? Guid.Parse("33333333-3333-3333-3333-333333333333"),
            PatternId = Guid.Parse("44444444-4444-4444-4444-444444444444"),
            PatternVersionId = Guid.Parse("55555555-5555-5555-5555-555555555555"),
            PatternKey = "storage.encrypt-at-rest",
            FrozenPatternVersion = "1.0.0",
            AutomationLevel = RemediationAutomationLevel.Guided,
            Status = RemediationInstanceStatus.Classified,
            CloudResourceId = cloudResourceId,
            PathNarrativeJson = pathNarrative,
            CreatedUtc = DateTime.UtcNow,
            UpdatedUtc = DateTime.UtcNow,
        };
}
