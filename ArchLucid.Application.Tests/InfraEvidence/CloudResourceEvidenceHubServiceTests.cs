using ArchLucid.Application.InfraEvidence;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.Pagination;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Queries;

using ArchLucid.TestSupport.SealedManifest;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class CloudResourceEvidenceHubServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 26, 12, 0, 0, TimeSpan.Zero);

    private static ScopeContext CreateScope(Guid? tenantId = null) =>
        new()
        {
            TenantId = tenantId ?? Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };

    [Fact]
    public async Task TryGetHubAsync_unknown_cloud_resource_returns_not_found()
    {
        ScopeContext scope = CreateScope();
        FakeCloudResourceIdentityDirectory identityDirectory = new();

        CloudResourceEvidenceHubService service = CreateService(identityDirectory);

        CloudResourceEvidenceHubQueryResult result = await service.TryGetHubAsync(
            scope,
            Guid.NewGuid(),
            new CloudResourceEvidenceHubQuery(),
            CancellationToken.None);

        result.Succeeded.Should().BeFalse();
        result.ErrorMessage.Should().Contain("not found");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TryGetHubAsync_explicit_run_denial_stops_before_any_evidence_read(bool configured)
    {
        ScopeContext scope = CreateScope();
        Guid runId = Guid.NewGuid();
        Mock<ICloudResourceIdentityDirectory> identity = new(MockBehavior.Strict);
        Mock<IAuthorityQueryService> authority = new(MockBehavior.Strict);
        Mock<IAzureInventorySnapshotRepository> snapshots = new(MockBehavior.Strict);
        Mock<IInfraEvidenceRunReadAccess> access = new(MockBehavior.Strict);
        access.Setup(a => a.CanReadRunAsync(scope, runId, CancellationToken.None)).ReturnsAsync(false);
        CloudResourceEvidenceHubService service = CreateService(identity.Object,
            authorityQueryService: authority.Object, snapshotRepository: snapshots.Object,
            runReadAccess: configured ? access.Object : null);

        CloudResourceEvidenceHubQueryResult result = await service.TryGetHubAsync(scope, Guid.NewGuid(),
            new CloudResourceEvidenceHubQuery { RunId = runId, SnapshotId = Guid.NewGuid() });

        result.Succeeded.Should().BeFalse();
        result.Hub.Should().BeNull();
        result.ErrorMessage.Should().Contain("not found");
        access.Verify(a => a.CanReadRunAsync(scope, runId, CancellationToken.None),
            configured ? Times.Once() : Times.Never());
        identity.VerifyNoOtherCalls();
        authority.VerifyNoOtherCalls();
        snapshots.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("tenant")]
    [InlineData("workspace")]
    [InlineData("project")]
    public async Task TryGetHubAsync_wrong_scope_stops_before_reading_snapshot_evidence(string mismatch)
    {
        Guid cloudResourceId = Guid.NewGuid();
        ScopeContext scope = CreateScope();

        FakeCloudResourceIdentityDirectory identityDirectory = new();
        identityDirectory.Records[cloudResourceId] = new CloudResourceIdentityRecord
        {
            CloudResourceId = cloudResourceId,
            TenantId = mismatch == "tenant" ? Guid.NewGuid() : scope.TenantId,
            WorkspaceId = mismatch == "workspace" ? Guid.NewGuid() : scope.WorkspaceId,
            ProjectId = mismatch == "project" ? Guid.NewGuid() : scope.ProjectId,
            Provider = CloudProvider.Azure,
            ExternalResourceIdNormalized =
                "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Compute/virtualMachines/vm-1",
            LastSeenSnapshotId = Guid.NewGuid(),
        };

        Mock<IAzureInventorySnapshotRepository> snapshots = new(MockBehavior.Strict);
        CloudResourceEvidenceHubService service = CreateService(identityDirectory, snapshotRepository: snapshots.Object);

        CloudResourceEvidenceHubQueryResult result = await service.TryGetHubAsync(
            scope,
            cloudResourceId,
            new CloudResourceEvidenceHubQuery(),
            CancellationToken.None);

        result.Succeeded.Should().BeFalse();
        snapshots.VerifyNoOtherCalls();
    }


    [Fact]
    public async Task TryGetHubAsync_empty_snapshot_query_uses_last_seen_snapshot_for_hub_slice()
    {
        Guid cloudResourceId = Guid.NewGuid();
        Guid lastSeenSnapshotId = Guid.NewGuid();
        ScopeContext scope = CreateScope();

        FakeCloudResourceIdentityDirectory identityDirectory = new();
        identityDirectory.Records[cloudResourceId] = new CloudResourceIdentityRecord
        {
            CloudResourceId = cloudResourceId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            Provider = CloudProvider.Azure,
            ExternalResourceIdNormalized =
                "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Compute/virtualMachines/vm-1",
            LastSeenSnapshotId = lastSeenSnapshotId,
        };

        Mock<IAzureInventorySnapshotRepository> snapshotRepository = new();
        AllowSnapshot(snapshotRepository, scope, lastSeenSnapshotId,
            DateTime.SpecifyKind(Now.UtcDateTime.AddDays(-7).AddTicks(1), DateTimeKind.Unspecified));
        snapshotRepository
            .Setup(repo => repo.ListResourcesBySnapshotIdPagedAsync(
                scope,
                lastSeenSnapshotId,
                It.IsAny<int>(),
                It.IsAny<int>(),
                cloudResourceId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<AzureInventoryResourceRecord>(), 0));

        CloudResourceEvidenceHubService service = CreateService(
            identityDirectory,
            snapshotRepository: snapshotRepository.Object);

        CloudResourceEvidenceHubQueryResult result = await service.TryGetHubAsync(
            scope,
            cloudResourceId,
            new CloudResourceEvidenceHubQuery { SnapshotId = Guid.Empty },
            CancellationToken.None);

        result.Succeeded.Should().BeTrue();
        snapshotRepository.Verify(
            repo => repo.ListResourcesBySnapshotIdPagedAsync(
                scope,
                lastSeenSnapshotId,
                It.IsAny<int>(),
                It.IsAny<int>(),
                cloudResourceId,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData(168, "too old")]
    [InlineData(169, "too old")]
    [InlineData(-1, "in the future")]
    [InlineData(null, "no capture timestamp")]
    public async Task TryGetHubAsync_current_snapshot_rejects_unusable_capture_time_before_payload(
        int? ageHours, string reason)
    {
        ScopeContext scope = CreateScope();
        Guid snapshotId = Guid.NewGuid(), cloudResourceId = Guid.NewGuid();
        FakeCloudResourceIdentityDirectory identity = IdentityFor(scope, cloudResourceId, snapshotId);
        Mock<IAzureInventorySnapshotRepository> snapshots = new(MockBehavior.Strict);
        snapshots.Setup(repo => repo.TryGetBySnapshotIdAsync(scope, snapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AzureInventorySnapshotRecord
            {
                SnapshotId = snapshotId, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId,
                ProjectId = scope.ProjectId,
                CapturedUtc = ageHours.HasValue ? Now.UtcDateTime.AddHours(-ageHours.Value) : null,
                CreatedUtc = Now.UtcDateTime,
                UpdatedUtc = Now.UtcDateTime,
            });
        Mock<IAdvisoryTerraformRepresentationRepository> mappings = new(MockBehavior.Strict);
        CloudResourceEvidenceHubService service = CreateService(
            identity, snapshotRepository: snapshots.Object, terraformRepository: mappings.Object);

        Func<Task> read = () => service.TryGetHubAsync(scope, cloudResourceId, new CloudResourceEvidenceHubQuery());

        await read.Should().ThrowAsync<ConflictException>().WithMessage($"*{reason}*");
        snapshots.Verify(repo => repo.TryGetBySnapshotIdAsync(scope, snapshotId, It.IsAny<CancellationToken>()), Times.Once);
        snapshots.VerifyNoOtherCalls();
        mappings.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task TryGetHubAsync_historical_snapshot_ignores_age_and_does_not_query_last_seen()
    {
        ScopeContext scope = CreateScope();
        Guid pinnedId = Guid.NewGuid(), latestId = Guid.NewGuid(), cloudResourceId = Guid.NewGuid();
        FakeCloudResourceIdentityDirectory identity = IdentityFor(scope, cloudResourceId, latestId);
        Mock<IAzureInventorySnapshotRepository> snapshots = new(MockBehavior.Strict);
        AllowSnapshot(snapshots, scope, pinnedId, Now.UtcDateTime.AddYears(-1));
        snapshots.Setup(repo => repo.ListResourcesBySnapshotIdPagedAsync(
                scope, pinnedId, 1, 1, cloudResourceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(((IReadOnlyList<AzureInventoryResourceRecord>, int)?)null);
        CloudResourceEvidenceHubService service = CreateService(identity, snapshotRepository: snapshots.Object);

        CloudResourceEvidenceHubQueryResult result = await service.TryGetHubAsync(
            scope, cloudResourceId, new CloudResourceEvidenceHubQuery { SnapshotId = pinnedId });

        result.Succeeded.Should().BeTrue();
        snapshots.Verify(repo => repo.TryGetBySnapshotIdAsync(scope, pinnedId, It.IsAny<CancellationToken>()), Times.Once);
        snapshots.Verify(repo => repo.ListResourcesBySnapshotIdPagedAsync(
            scope, pinnedId, 1, 1, cloudResourceId, It.IsAny<CancellationToken>()), Times.Once);
        snapshots.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task TryGetHubAsync_pinned_run_without_inventory_pin_does_not_read_last_seen_snapshot()
    {
        ScopeContext scope = CreateScope();
        Guid runId = Guid.NewGuid(), snapshotId = Guid.NewGuid(), cloudResourceId = Guid.NewGuid();
        FakeCloudResourceIdentityDirectory identity = IdentityFor(scope, cloudResourceId, snapshotId);
        Mock<IAzureInventorySnapshotRepository> snapshots = new(MockBehavior.Strict);
        Mock<IInfraEvidenceRunReadAccess> access = new(MockBehavior.Strict);
        access.Setup(a => a.CanReadRunAsync(scope, runId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        CloudResourceEvidenceHubService service = CreateService(
            identity, snapshotRepository: snapshots.Object, runReadAccess: access.Object,
            authorityQueryService: SealedManifestHashTestSupport.CreateAuthorityQueryServiceForAnyRun());

        CloudResourceEvidenceHubQueryResult result = await service.TryGetHubAsync(
            scope, cloudResourceId, new CloudResourceEvidenceHubQuery { RunId = runId });

        result.Succeeded.Should().BeTrue();
        result.Hub!.CurrentConfiguration.Should().BeNull();
        snapshots.VerifyNoOtherCalls();
    }

    private static FakeCloudResourceIdentityDirectory IdentityFor(ScopeContext scope, Guid cloudResourceId, Guid snapshotId)
    {
        FakeCloudResourceIdentityDirectory identities = new();
        identities.Records[cloudResourceId] = new CloudResourceIdentityRecord
        {
            CloudResourceId = cloudResourceId, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId, LastSeenSnapshotId = snapshotId,
        };
        return identities;
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task TryGetHubAsync_unavailable_snapshot_never_reaches_citations_or_mappings(
        bool explicitlyRequested, bool mismatchedHeader)
    {
        ScopeContext scope = CreateScope();
        Guid cloudResourceId = Guid.NewGuid(), snapshotId = Guid.NewGuid();
        FakeCloudResourceIdentityDirectory identities = new();
        identities.Records[cloudResourceId] = new CloudResourceIdentityRecord
        {
            CloudResourceId = cloudResourceId, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId, LastSeenSnapshotId = snapshotId, SubscriptionOrAccountId = "sub",
        };

        Mock<IAzureInventorySnapshotRepository> snapshots = new(MockBehavior.Strict);
        snapshots.Setup(repo => repo.TryGetBySnapshotIdAsync(scope, snapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(mismatchedHeader
                ? new AzureInventorySnapshotRecord
                {
                    SnapshotId = snapshotId, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId,
                    ProjectId = Guid.NewGuid(),
                }
                : null);
        Mock<IAdvisoryTerraformRepresentationRepository> mappings = new(MockBehavior.Strict);
        Mock<IArchitectureDiagramReconciliationRepository> citations = new(MockBehavior.Strict);
        CloudResourceEvidenceHubService service = CreateService(
            identities, snapshotRepository: snapshots.Object, terraformRepository: mappings.Object,
            citationRepository: citations.Object);

        CloudResourceEvidenceHubQueryResult result = await service.TryGetHubAsync(
            scope, cloudResourceId, new CloudResourceEvidenceHubQuery
            { SnapshotId = explicitlyRequested ? snapshotId : null });

        result.Succeeded.Should().Be(!explicitlyRequested);

        if (explicitlyRequested)
            result.ErrorMessage.Should().Be("Snapshot was not found in the current project scope.");
        else
        {
            CloudResourceEvidenceHubResponse hub = result.Hub!;
            hub.TerraformAddress.Should().BeNull();
            hub.RecentChanges.Should().BeEmpty();
        }

        snapshots.Verify(repo => repo.TryGetBySnapshotIdAsync(scope, snapshotId, It.IsAny<CancellationToken>()), Times.Once);
        snapshots.VerifyNoOtherCalls();
        citations.VerifyNoOtherCalls();
        mappings.VerifyNoOtherCalls();
    }
    [Fact]
    public async Task TryGetHubAsync_pages_architecture_findings_and_labels_finding_streams_separately()
    {
        Guid cloudResourceId = Guid.NewGuid();
        Guid tenantId = Guid.NewGuid();
        Guid snapshotId = Guid.NewGuid();
        Guid runId = Guid.NewGuid();
        ScopeContext scope = CreateScope(tenantId);

        const string externalResourceId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Compute/virtualMachines/vm-1";

        FakeCloudResourceIdentityDirectory identityDirectory = new();
        identityDirectory.Records[cloudResourceId] = new CloudResourceIdentityRecord
        {
            CloudResourceId = cloudResourceId,
            TenantId = tenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            Provider = CloudProvider.Azure,
            ExternalResourceIdNormalized = externalResourceId,
            LastSeenSnapshotId = snapshotId,
        };

        FakeOperationalSecurityFindingRepository operationalRepository = new();
        operationalRepository.Findings.Add(new OperationalSecurityFindingRecord
        {
            FindingId = Guid.NewGuid(),
            TenantId = tenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            Provider = CloudProvider.Azure,
            SourceSystem = "defender",
            SourceFindingId = "finding-1",
            CloudResourceId = cloudResourceId,
            Title = "Public endpoint exposure",
            Severity = "High",
            Status = OperationalSecurityFindingStatus.Open,
            FirstObservedUtc = DateTime.UtcNow,
            LastObservedUtc = DateTime.UtcNow,
            PayloadHashSha256 = [],
            CreatedUtc = DateTime.UtcNow,
            UpdatedUtc = DateTime.UtcNow,
        });

        Mock<IAuthorityQueryService> authorityQuery = new();
        authorityQuery
            .Setup(service => service.GetRunDetailForBuyerSummaryAsync(scope, runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunDetailDto
            {
                Run = new RunRecord { RunId = runId },
                FindingsSnapshot = new FindingsSnapshot
                {
                    Findings =
                    [
                        new Finding
                        {
                            FindingId = "arch-finding-1",
                            Title = "Subnet segmentation gap",
                            Severity = FindingSeverity.Warning,
                            RelatedNodeIds = ["node-vm-1"],
                        },
                        new Finding
                        {
                            FindingId = "arch-finding-2",
                            Title = "Zone coverage gap",
                            Severity = FindingSeverity.Warning,
                            Rationale = $"Check zone coverage for {externalResourceId}.",
                        },
                        new Finding
                        {
                            FindingId = "arch-finding-other-node",
                            Title = "Availability gap on the other VM",
                            Severity = FindingSeverity.Warning,
                            RelatedNodeIds = ["node-vm-10"],
                        },
                        new Finding
                        {
                            FindingId = "arch-finding-other-text",
                            Title = $"Review scaling for {externalResourceId}0",
                            Severity = FindingSeverity.Warning,
                        },
                    ],
                },
                GraphSnapshot = new GraphSnapshot
                {
                    Nodes =
                    [
                        new GraphNode
                        {
                            NodeId = "node-vm-1",
                            NodeType = "Compute",
                            Label = "vm-1",
                            SourceId = externalResourceId,
                        },
                        new GraphNode
                        {
                            NodeId = "node-vm-10",
                            NodeType = "Compute",
                            Label = "vm-10",
                            Properties = new() { ["armResourceId"] = externalResourceId + "0" },
                        },
                    ],
                },
            });

        authorityQuery
            .Setup(service => service.GetRunDetailForManifestCompareAsync(scope, runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunDetailDto
            {
                Run = new RunRecord { RunId = runId },
                GoldenManifest = new ManifestDocument
                {
                    RunId = runId,
                    ManifestHash = SealedManifestHashTestSupport.DefaultHash,
                },
            });

        Mock<IInfraEvidenceRunReadAccess> access = new(MockBehavior.Strict);
        access.SetupSequence(a => a.CanReadRunAsync(scope, runId, CancellationToken.None))
            .ReturnsAsync(true)
            .ReturnsAsync(true)
            .ReturnsAsync(false);
        CloudResourceEvidenceHubService hubService = CreateService(
            identityDirectory,
            operationalRepository: operationalRepository,
            authorityQueryService: authorityQuery.Object,
            manifestHashService: SealedManifestHashTestSupport.CreateManifestHashService(),
            runReadAccess: access.Object);

        CloudResourceEvidenceHubQueryResult result = await hubService.TryGetHubAsync(
            scope,
            cloudResourceId,
            new CloudResourceEvidenceHubQuery { RunId = runId, SnapshotId = snapshotId, PageSize = 1 },
            CancellationToken.None);

        result.Succeeded.Should().BeTrue();
        result.Hub.Should().NotBeNull();

        result.Hub!.OperationalSecurityFindings.StreamKind
            .Should().Be(CloudResourceEvidenceFindingStreamKinds.OperationalSecurity);
        result.Hub.OperationalSecurityFindings.StreamLabel
            .Should().Be(CloudResourceEvidenceFindingStreamLabels.OperationalSecurity);
        result.Hub.OperationalSecurityFindings.Items.Should().ContainSingle();
        result.Hub.OperationalSecurityFindings.Items[0].StreamKind
            .Should().Be(CloudResourceEvidenceFindingStreamKinds.OperationalSecurity);

        result.Hub.ArchitectureReviewFindings.StreamKind
            .Should().Be(CloudResourceEvidenceFindingStreamKinds.ArchitectureReview);
        result.Hub.ArchitectureReviewFindings.StreamLabel
            .Should().Be(CloudResourceEvidenceFindingStreamLabels.ArchitectureReview);
        result.Hub.ArchitectureReviewFindings.Items.Should().ContainSingle();
        result.Hub.ArchitectureReviewFindings.Items[0].StreamKind
            .Should().Be(CloudResourceEvidenceFindingStreamKinds.ArchitectureReview);
        result.Hub.ArchitectureReviewFindings.Items[0].Title.Should().Be("Subnet segmentation gap");
        result.Hub.ArchitectureReviewFindings.TotalCount.Should().Be(2);
        result.Hub.ArchitectureReviewFindings.HasMore.Should().BeTrue();

        CloudResourceEvidenceHubQueryResult nextPage = await hubService.TryGetHubAsync(
            scope,
            cloudResourceId,
            new CloudResourceEvidenceHubQuery { RunId = runId, SnapshotId = snapshotId, Page = 2, PageSize = 1 },
            CancellationToken.None);

        nextPage.Succeeded.Should().BeTrue();
        nextPage.Hub!.ArchitectureReviewFindings.Items.Should().ContainSingle()
            .Which.Title.Should().Be("Zone coverage gap");
        nextPage.Hub.ArchitectureReviewFindings.TotalCount.Should().Be(2);
        nextPage.Hub.ArchitectureReviewFindings.HasMore.Should().BeFalse();

        authorityQuery.Invocations.Clear();
        CloudResourceEvidenceHubQueryResult revoked = await hubService.TryGetHubAsync(
            scope, cloudResourceId, new CloudResourceEvidenceHubQuery { RunId = runId, SnapshotId = snapshotId });
        revoked.Succeeded.Should().BeFalse();
        revoked.Hub.Should().BeNull();
        access.Verify(a => a.CanReadRunAsync(scope, runId, CancellationToken.None), Times.Exactly(3));
        authorityQuery.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task TryGetHubAsync_loads_only_requested_resource_slice_without_full_snapshot_detail()
    {
        Guid cloudResourceId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01");
        Guid otherCloudResourceId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa02");
        Guid tenantId = Guid.NewGuid();
        Guid snapshotId = Guid.NewGuid();
        ScopeContext scope = CreateScope(tenantId);

        const string externalResourceId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Compute/virtualMachines/vm-target";

        const string otherExternalResourceId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Compute/virtualMachines/vm-other";

        Guid targetResourceRowId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb1");
        Guid otherResourceRowId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb2");

        FakeCloudResourceIdentityDirectory identityDirectory = new();
        identityDirectory.Records[cloudResourceId] = new CloudResourceIdentityRecord
        {
            CloudResourceId = cloudResourceId,
            TenantId = tenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            Provider = CloudProvider.Azure,
            ExternalResourceIdNormalized = externalResourceId,
            ResourceType = "Microsoft.Compute/virtualMachineScaleSets",
            LastSeenSnapshotId = snapshotId,
            SubscriptionOrAccountId = "sub",
        };

        Mock<IAzureInventorySnapshotRepository> snapshotRepository = new();
        AllowSnapshot(snapshotRepository, scope, snapshotId);
        snapshotRepository
            .Setup(repo => repo.TryGetSnapshotDetailAsync(It.IsAny<ScopeContext>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AzureInventorySnapshotDetailReadModel());
        snapshotRepository
            .Setup(repo => repo.ListResourcesBySnapshotIdPagedAsync(
                scope,
                snapshotId,
                1,
                1,
                cloudResourceId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            (
                new List<AzureInventoryResourceRecord>
                {
                    new()
                    {
                        ResourceRowId = targetResourceRowId,
                        SnapshotId = snapshotId,
                        TenantId = tenantId,
                        CloudResourceId = cloudResourceId,
                        AzureResourceId = externalResourceId,
                        ResourceType = "Microsoft.Compute/virtualMachines",
                    },
                },
                1));
        snapshotRepository
            .Setup(repo => repo.ListResourcePropertiesByResourceRowIdAsync(
                scope,
                snapshotId,
                targetResourceRowId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new AzureInventoryResourcePropertyReadModel
                {
                    ResourceRowId = targetResourceRowId,
                    PropertyKey = "VMSIZE",
                    PropertyValue = "redacted",
                    IsRedacted = true,
                },
                new AzureInventoryResourcePropertyReadModel
                {
                    ResourceRowId = targetResourceRowId,
                    PropertyKey = "vmSize",
                    PropertyValue = "Standard_D2s_v3",
                    IsRedacted = false,
                },
                new AzureInventoryResourcePropertyReadModel
                {
                    ResourceRowId = targetResourceRowId,
                    PropertyKey = "VmSize",
                    PropertyValue = "Standard_D8s_v3",
                },
            ]);
        snapshotRepository
            .Setup(repo => repo.ListResourceTagsByResourceRowIdAsync(
                scope,
                snapshotId,
                targetResourceRowId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new AzureInventoryTagReadModel
                {
                    ResourceRowId = targetResourceRowId,
                    TagKey = "env",
                    TagValue = "dev",
                },
                new AzureInventoryTagReadModel
                {
                    ResourceRowId = targetResourceRowId,
                    TagKey = "ENV",
                    TagValue = "prod",
                },
            ]);
        snapshotRepository
            .Setup(repo => repo.ListResourceVisibilityRowsBySnapshotIdAsync(scope, snapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = targetResourceRowId,
                    AzureResourceId = externalResourceId,
                    ResourceType = "Microsoft.Compute/virtualMachines",
                },
                new AzureInventoryResourceRecord
                {
                    ResourceRowId = otherResourceRowId,
                    CloudResourceId = otherCloudResourceId,
                    AzureResourceId = otherExternalResourceId,
                    ResourceType = "Microsoft.Compute/virtualMachines",
                },
            ]);
        snapshotRepository
            .Setup(repo => repo.ListRelationshipsTouchingAzureResourceIdAsync(
                scope,
                snapshotId,
                externalResourceId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new AzureInventoryResourceRelationshipReadModel
                {
                    FromAzureResourceId = externalResourceId,
                    ToAzureResourceId = otherExternalResourceId,
                    RelationshipType = "connectedTo",
                },
            ]);
        snapshotRepository
            .Setup(repo => repo.ListRoleAssignmentsForAzureResourceScopeAsync(
                scope,
                snapshotId,
                externalResourceId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new AzureInventoryRoleAssignmentReadModel
                {
                    Scope = externalResourceId + "/nested",
                    PrincipalId = "principal-1",
                    RoleDefinitionId = "role-1",
                },
            ]);

        Mock<IAdvisoryTerraformRepresentationRepository> terraformRepository = new();
        terraformRepository
            .Setup(repo => repo.TryGetMappingByCloudResourceIdAsync(
                scope,
                snapshotId,
                cloudResourceId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AdvisoryTerraformResourceMappingRecord
            {
                CloudResourceId = cloudResourceId,
                TerraformAddress = "azurerm_virtual_machine.vm_target",
                GenerationMethod = AdvisoryTerraformGenerationMethod.SnapshotReconstruction,
            });

        CloudResourceEvidenceHubService hubService = CreateService(
            identityDirectory,
            snapshotRepository: snapshotRepository.Object,
            terraformRepository: terraformRepository.Object);

        CloudResourceEvidenceHubQueryResult result = await hubService.TryGetHubAsync(
            scope,
            cloudResourceId,
            new CloudResourceEvidenceHubQuery { SnapshotId = snapshotId },
            CancellationToken.None);

        result.Succeeded.Should().BeTrue();
        result.Hub!.ResourceType.Should().Be("Microsoft.Compute/virtualMachines",
            "an explicitly selected snapshot supplies its own resource type");
        result.Hub!.CurrentConfiguration.Should().NotBeNull();
        result.Hub.CurrentConfiguration!.Properties.Should().HaveCount(1);
        result.Hub.CurrentConfiguration.Properties["vmSize"].Should().Be("Standard_D2s_v3");
        result.Hub.CurrentConfiguration.Properties.Should().ContainKey("vmSize");
        result.Hub.CurrentConfiguration.Tags.Should().HaveCount(1);
        result.Hub.CurrentConfiguration.Tags["env"].Should().Be("dev");
        result.Hub.CurrentConfiguration.Tags.Should().ContainKey("env");
        result.Hub.NetworkRelationships.Should().ContainSingle();
        result.Hub.RbacAssignments.Should().ContainSingle();
        result.Hub.TerraformAddress.Should().Be("azurerm_virtual_machine.vm_target");

        snapshotRepository.Verify(
            repo => repo.TryGetSnapshotDetailAsync(It.IsAny<ScopeContext>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
        terraformRepository.Verify(
            repo => repo.ListMappingsBySnapshotIdAsync(It.IsAny<ScopeContext>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task TryGetHubAsync_uses_paged_operational_findings_by_cloud_resource_id()
    {
        Guid cloudResourceId = Guid.NewGuid();
        Guid otherCloudResourceId = Guid.NewGuid();
        Guid tenantId = Guid.NewGuid();
        ScopeContext scope = CreateScope(tenantId);

        FakeCloudResourceIdentityDirectory identityDirectory = new();
        identityDirectory.Records[cloudResourceId] = new CloudResourceIdentityRecord
        {
            CloudResourceId = cloudResourceId,
            TenantId = tenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            Provider = CloudProvider.Azure,
            ExternalResourceIdNormalized =
                "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/primary",
            LastSeenSnapshotId = Guid.NewGuid(),
        };

        FakeOperationalSecurityFindingRepository operationalRepository = new();
        operationalRepository.Findings.Add(new OperationalSecurityFindingRecord
        {
            FindingId = Guid.NewGuid(),
            TenantId = tenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            Provider = CloudProvider.Azure,
            SourceSystem = "defender",
            SourceFindingId = "finding-target",
            CloudResourceId = cloudResourceId,
            Title = "Target resource finding",
            Severity = "High",
            Status = OperationalSecurityFindingStatus.Open,
            FirstObservedUtc = DateTime.UtcNow,
            LastObservedUtc = DateTime.UtcNow,
            PayloadHashSha256 = [],
            CreatedUtc = DateTime.UtcNow,
            UpdatedUtc = DateTime.UtcNow,
        });
        operationalRepository.Findings.Add(new OperationalSecurityFindingRecord
        {
            FindingId = Guid.NewGuid(),
            TenantId = tenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            Provider = CloudProvider.Azure,
            SourceSystem = "defender",
            SourceFindingId = "finding-other",
            CloudResourceId = otherCloudResourceId,
            Title = "Other resource finding",
            Severity = "Medium",
            Status = OperationalSecurityFindingStatus.Open,
            FirstObservedUtc = DateTime.UtcNow,
            LastObservedUtc = DateTime.UtcNow,
            PayloadHashSha256 = [],
            CreatedUtc = DateTime.UtcNow,
            UpdatedUtc = DateTime.UtcNow,
        });

        CloudResourceEvidenceHubService hubService = CreateService(
            identityDirectory,
            operationalRepository: operationalRepository);

        CloudResourceEvidenceHubQueryResult result = await hubService.TryGetHubAsync(
            scope,
            cloudResourceId,
            new CloudResourceEvidenceHubQuery(),
            CancellationToken.None);

        result.Succeeded.Should().BeTrue();
        result.Hub.Should().NotBeNull();
        result.Hub!.OperationalSecurityFindings.Items.Should().ContainSingle();
        result.Hub.OperationalSecurityFindings.Items[0].Title.Should().Be("Target resource finding");
        result.Hub.OperationalSecurityFindings.TotalCount.Should().Be(1);
    }

    private static void AllowSnapshot(
        Mock<IAzureInventorySnapshotRepository> repository, ScopeContext scope, Guid id, DateTime? capturedUtc = null) =>
        repository.Setup(repo => repo.TryGetBySnapshotIdAsync(scope, id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AzureInventorySnapshotRecord
            {
                SnapshotId = id, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId,
                CapturedUtc = capturedUtc ?? DateTime.SpecifyKind(Now.UtcDateTime.AddDays(-6), DateTimeKind.Unspecified),
            });

    private static CloudResourceEvidenceHubService CreateService(
        ICloudResourceIdentityDirectory identityDirectory,
        FakeOperationalSecurityFindingRepository? operationalRepository = null,
        IAuthorityQueryService? authorityQueryService = null,
        IManifestHashService? manifestHashService = null,
        IAzureInventorySnapshotRepository? snapshotRepository = null,
        IAdvisoryTerraformRepresentationRepository? terraformRepository = null,
        IArchitectureDiagramReconciliationRepository? citationRepository = null,
        IInfraEvidenceRunReadAccess? runReadAccess = null)
    {
        operationalRepository ??= new FakeOperationalSecurityFindingRepository();

        Mock<IAzureInventorySnapshotRepository> snapshotRepositoryMock = new();
        Mock<IAzureInventoryDiffRepository> diffRepository = new();
        Mock<IAdvisoryTerraformRepresentationRepository> terraformRepositoryMock = new();
        Mock<IDiagramInfrastructureReconciliationService> diagramReconciliation = new();
        Mock<IProjectScopedRemediationInstanceRepository> remediationRepository = new();
        Mock<IAuthorityQueryService> authorityQuery = new();
        Mock<ICloudResourceAuditLineageResolver> auditLineageResolver = new();
        Mock<IArchitectureDiagramReconciliationRepository> reconciliationRepository = new();

        reconciliationRepository
            .Setup(repo => repo.ListRunIdsBySnapshotAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Guid>());
        reconciliationRepository
            .Setup(repo => repo.ListRunIdsBySnapshotIdsAsync(
                It.IsAny<Guid>(),
                It.IsAny<IReadOnlyList<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ArchitectureDiagramReconciliationSnapshotRunRecord>());

        snapshotRepositoryMock
            .Setup(repo => repo.TryGetBySnapshotIdAsync(It.IsAny<ScopeContext>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ScopeContext scope, Guid id, CancellationToken _) => new AzureInventorySnapshotRecord
            {
                SnapshotId = id, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId,
                CapturedUtc = Now.UtcDateTime,
            });
        snapshotRepositoryMock
            .Setup(repo => repo.ListResourcesBySnapshotIdPagedAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<Guid>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<Guid?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(((IReadOnlyList<AzureInventoryResourceRecord>, int)?)null);

        auditLineageResolver
            .Setup(resolver => resolver.ResolveAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<Guid>(),
                It.IsAny<CloudResourceEvidenceHubQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CloudResourceAuditLineageLink
            {
                Available = false,
                DegradedReason = "No audit evidence snapshot rows reference this cloud resource yet.",
            });

        remediationRepository
            .Setup(repo => repo.ListByCloudResourceIdPagedInScopeAsync(
                It.IsAny<ProjectScopeKey>(),
                It.IsAny<Guid>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(([], 0));

        operationalRepository.Findings.ForEach(row =>
        {
            if (operationalRepository.TenantId == Guid.Empty)
                operationalRepository.TenantId = row.TenantId;
        });

        terraformRepositoryMock
            .Setup(repo => repo.TryGetMappingByCloudResourceIdAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((AdvisoryTerraformResourceMappingRecord?)null);

        return new CloudResourceEvidenceHubService(
            identityDirectory,
            snapshotRepository ?? snapshotRepositoryMock.Object,
            diffRepository.Object,
            terraformRepository ?? terraformRepositoryMock.Object,
            diagramReconciliation.Object,
            new ProjectScopedOperationalSecurityFindingRepositoryAdapter(operationalRepository),
            remediationRepository.Object,
            citationRepository ?? reconciliationRepository.Object,
            authorityQueryService ?? authorityQuery.Object,
            auditLineageResolver.Object,
            manifestHashService ?? SealedManifestHashTestSupport.CreateManifestHashService(),
            runReadAccess,
            new TestClock());
    }

    private sealed class TestClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class FakeCloudResourceIdentityDirectory : ICloudResourceIdentityDirectory
    {
        public Dictionary<Guid, CloudResourceIdentityRecord> Records { get; } = [];

        public Task<CloudResourceIdentityRecord> UpsertOnSnapshotAsync(
            ScopeContext scope,
            CloudProvider provider,
            string externalResourceId,
            Guid snapshotId,
            string? resourceType,
            string? subscriptionOrAccountId,
            string? resourceGroupOrProject,
            string? region,
            string? displayName,
            CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<CloudResourceIdentityRecord?> TryGetByExternalIdAsync(
            ScopeContext scope,
            CloudProvider provider,
            string externalResourceId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<CloudResourceIdentityRecord?>(null);

        public Task<CloudResourceIdentityRecord?> TryGetByCloudResourceIdAsync(
            ScopeContext scope,
            Guid cloudResourceId,
            CancellationToken cancellationToken = default)
        {
            if (Records.TryGetValue(cloudResourceId, out CloudResourceIdentityRecord? record))
                return Task.FromResult<CloudResourceIdentityRecord?>(record);

            return Task.FromResult<CloudResourceIdentityRecord?>(null);
        }

        public Task<CloudResourceIdentityRecord?> TryGetByCloudResourceIdInScopeAsync(
            ScopeContext scope, Guid cloudResourceId, CancellationToken cancellationToken = default) =>
            TryGetByCloudResourceIdAsync(scope, cloudResourceId, cancellationToken);

        public Task UpdateResourceCloudResourceIdAsync(
            ScopeContext scope,
            Guid resourceRowId,
            Guid cloudResourceId,
            CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task<(IReadOnlyList<CloudResourceExplorerListItem> Items, int TotalCount)> ListForExplorerAsync(
            ScopeContext scope,
            string? namePrefix,
            string? resourceType,
            string? resourceGroup,
            CloudResourceExplorerWorkQueue workQueue,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default)
            => Task.FromResult<(IReadOnlyList<CloudResourceExplorerListItem> Items, int TotalCount)>(
                (Records.Values
                    .Where(row => row.TenantId == scope.TenantId)
                    .Select(row => new CloudResourceExplorerListItem
                    {
                        Identity = row,
                        WorkCounts = new CloudResourceExplorerWorkCounts(),
                    })
                    .ToList(),
                Records.Count));
    }

    private sealed class FakeOperationalSecurityFindingRepository : IOperationalSecurityFindingRepository
    {
        public Guid TenantId { get; set; }

        public List<OperationalSecurityFindingRecord> Findings { get; } = [];

        public Task<OperationalSecurityFindingRecord?> TryGetByNaturalKeyAsync(
            Guid tenantId,
            CloudProvider provider,
            string sourceSystem,
            string sourceFindingId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<OperationalSecurityFindingRecord?>(null);

        public Task<OperationalSecurityFindingRecord?> TryGetByIdAsync(
            Guid tenantId,
            Guid findingId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<OperationalSecurityFindingRecord?>(null);

        public Task<IReadOnlyList<OperationalSecurityFindingRecord>> ListByTenantAsync(
            Guid tenantId,
            OperationalSecurityFindingStatus? status,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<OperationalSecurityFindingRecord>>(
                Findings.Where(row => row.TenantId == tenantId).ToList());

        public Task<(IReadOnlyList<OperationalSecurityFindingRecord> Items, int TotalCount)> ListByCloudResourceIdPagedAsync(
            Guid tenantId,
            Guid cloudResourceId,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default)
        {
            List<OperationalSecurityFindingRecord> filtered = Findings
                .Where(row => row.TenantId == tenantId && row.CloudResourceId == cloudResourceId)
                .OrderByDescending(row => row.LastObservedUtc)
                .ToList();

            int skip = PaginationDefaults.ToSkip(page, pageSize);
            List<OperationalSecurityFindingRecord> pageItems = filtered.Skip(skip).Take(pageSize).ToList();

            return Task.FromResult<(IReadOnlyList<OperationalSecurityFindingRecord> Items, int TotalCount)>(
                (pageItems, filtered.Count));
        }

        public Task<IReadOnlyList<Guid>> ListFindingIdsByPathIdAsync(
            Guid tenantId,
            Guid pathId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Guid>>([]);

        public Task<IReadOnlyList<OperationalSecurityFindingMetadataRecord>> ListMetadataByFindingAsync(
            Guid tenantId,
            Guid findingId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<OperationalSecurityFindingMetadataRecord>>([]);

        public Task<IReadOnlyList<OperationalSecurityFindingObservationRecord>> ListObservationsByFindingAsync(
            Guid tenantId,
            Guid findingId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<OperationalSecurityFindingObservationRecord>>([]);

        public Task InsertAsync(
            OperationalSecurityFindingRecord finding,
            IReadOnlyList<OperationalSecurityFindingMetadataRecord> metadata,
            OperationalSecurityFindingObservationRecord observation,
            CancellationToken cancellationToken = default,
            System.Data.IDbConnection? connection = null,
            System.Data.IDbTransaction? transaction = null)
            => Task.CompletedTask;

        public Task UpdateAsync(
            OperationalSecurityFindingRecord finding,
            IReadOnlyList<OperationalSecurityFindingMetadataRecord> metadata,
            OperationalSecurityFindingObservationRecord? observation,
            CancellationToken cancellationToken = default,
            System.Data.IDbConnection? connection = null,
            System.Data.IDbTransaction? transaction = null)
            => Task.CompletedTask;
    }
}
