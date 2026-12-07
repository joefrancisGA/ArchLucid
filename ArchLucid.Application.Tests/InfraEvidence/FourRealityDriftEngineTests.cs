using System.Text.Json;

using ArchLucid.Application.InfraEvidence.OperationalSecurityFindings;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.Audit;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.Scoping;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

using ArchLucid.Persistence.Transactions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class FourRealityDriftEngineTests
{
    private static readonly Guid TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly Guid CurrentSnapshotId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly Guid PriorSnapshotId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");
    private static readonly Guid SourcePathId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid StorageCloudResourceId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid ChangeId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid DiffId = Guid.Parse("44444444-4444-4444-4444-444444444444");

    private const string SubscriptionId = "55555555-5555-5555-5555-555555555555";
    private const string StorageArm =
        "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1";

    [Fact]
    public async Task RunAsync_terraform_private_observed_public_emits_drift_path_and_finding()
    {
        ScopeContext scope = CreateScope();
        AzureInventorySnapshotDetailReadModel currentSnapshot = BuildSnapshot(
            CurrentSnapshotId,
            enablePublicNetworkAccess: true,
            terraformPublicNetworkAccess: "disabled");

        InMemorySecurityEvidencePathRepository pathRepository = new();
        SeedPrivilegePath(pathRepository);

        InMemoryOperationalSecurityFindingRepository findingRepository = new();
        FourRealityDriftEngine sut = CreateEngine(
            scope,
            currentSnapshot,
            priorSnapshot: null,
            diffChanges: [],
            pathRepository,
            findingRepository);

        PrivilegePathEngineResult result = await sut.RunAsync(
            scope,
            CurrentSnapshotId,
            SecureNowArchitectConstants.SystemActorId,
            CancellationToken.None);

        result.Succeeded.Should().BeTrue();
        result.PathsDiscovered.Should().Be(1);

        SecurityEvidencePathRecord driftPath = pathRepository.StoredPaths
            .Should()
            .ContainSingle(path => path.PathKind == PathKind.FourRealityDrift)
            .Subject;

        OperationalSecurityFindingRecord finding = findingRepository.StoredFindings.Should().ContainSingle().Subject;
        finding.PathId.Should().Be(driftPath.PathId);
        finding.Severity.Should().Be(FourRealityDriftNarrative.SeverityNotScoredLabel);
        finding.BlastRadius.Should().Be(FourRealityDriftNarrative.BlastRadiusNotMeasuredLabel);
        finding.Description.Should().Contain("Advisory Terraform mapping");
        finding.Description.Should().Contain("design-control drift");
    }

    [Fact]
    public async Task RunAsync_identical_realities_emits_none()
    {
        ScopeContext scope = CreateScope();
        AzureInventorySnapshotDetailReadModel currentSnapshot = BuildSnapshot(
            CurrentSnapshotId,
            enablePublicNetworkAccess: false,
            terraformPublicNetworkAccess: "disabled");

        InMemorySecurityEvidencePathRepository pathRepository = new();
        SeedPrivilegePath(pathRepository);

        InMemoryOperationalSecurityFindingRepository findingRepository = new();
        FourRealityDriftEngine sut = CreateEngine(
            scope,
            currentSnapshot,
            priorSnapshot: BuildSnapshot(
                PriorSnapshotId,
                enablePublicNetworkAccess: false,
                terraformPublicNetworkAccess: "disabled"),
            diffChanges: [],
            pathRepository,
            findingRepository);

        PrivilegePathEngineResult result = await sut.RunAsync(
            scope,
            CurrentSnapshotId,
            SecureNowArchitectConstants.SystemActorId,
            CancellationToken.None);

        result.Succeeded.Should().BeTrue();
        result.PathsDiscovered.Should().Be(0);
        pathRepository.StoredPaths.Should().NotContain(path => path.PathKind == PathKind.FourRealityDrift);
        findingRepository.StoredFindings.Should().BeEmpty();
    }

    [Fact]
    public async Task RunAsync_without_diagram_uses_temporal_diff_and_cites_change_id()
    {
        ScopeContext scope = CreateScope();
        AzureInventorySnapshotDetailReadModel currentSnapshot = BuildSnapshot(
            CurrentSnapshotId,
            enablePublicNetworkAccess: true,
            terraformPublicNetworkAccess: null);
        AzureInventorySnapshotDetailReadModel priorSnapshot = BuildSnapshot(
            PriorSnapshotId,
            enablePublicNetworkAccess: false,
            terraformPublicNetworkAccess: null);

        InMemorySecurityEvidencePathRepository pathRepository = new();
        SeedPrivilegePath(pathRepository);

        InMemoryOperationalSecurityFindingRepository findingRepository = new();
        FourRealityDriftEngine sut = CreateEngine(
            scope,
            currentSnapshot,
            priorSnapshot,
            diffChanges:
            [
                new AzureInventoryChangeRecord
                {
                    ChangeId = ChangeId,
                    DiffId = DiffId,
                    SnapshotAId = PriorSnapshotId,
                    SnapshotBId = CurrentSnapshotId,
                    CloudResourceId = StorageCloudResourceId,
                    ChangeType = AzureInventoryChangeType.NetworkExposureChanged,
                    Property = "enablePublicNetworkAccess",
                    OldValue = "false",
                    NewValue = "true",
                },
            ],
            pathRepository,
            findingRepository);

        PrivilegePathEngineResult result = await sut.RunAsync(
            scope,
            CurrentSnapshotId,
            SecureNowArchitectConstants.SystemActorId,
            CancellationToken.None);

        result.Succeeded.Should().BeTrue();
        result.PathsDiscovered.Should().Be(1);

        OperationalSecurityFindingRecord finding = findingRepository.StoredFindings.Should().ContainSingle().Subject;
        finding.Description.Should().Contain($"ChangeId={ChangeId:D}");
        finding.InventoryDiffId.Should().Be(DiffId);
    }

    [Theory]
    [InlineData(false, "false", "true", false, false, 0)]
    [InlineData(false, "true", "false", false, false, 0)]
    [InlineData(false, null, "true", true, false, 0)]
    [InlineData(false, "Enabled", " true ", false, false, 1)]
    [InlineData(true, "true", "false", false, false, 0)]
    [InlineData(true, "false", "true", false, false, 0)]
    [InlineData(true, null, "false", true, false, 0)]
    [InlineData(true, "Disabled", " false ", false, false, 1)]
    [InlineData(true, "false", "true", false, true, 0)]
    public async Task RunAsync_inventory_requires_consistent_unredacted_evidence(
        bool historical, string? first, string last, bool redacted, bool wideningDiff, int expectedPaths)
    {
        List<(string Key, string Value, bool IsRedacted)> rows = [];
        if (first is not null)
            rows.Add(("enablePublicNetworkAccess", first, false));
        rows.Add(("ENABLEPUBLICNETWORKACCESS", last, redacted));

        AzureInventorySnapshotDetailReadModel currentSnapshot = BuildSnapshot(
            CurrentSnapshotId, enablePublicNetworkAccess: true,
            terraformPublicNetworkAccess: historical ? null : "disabled", inventoryRows: historical ? null : rows);
        AzureInventorySnapshotDetailReadModel? priorSnapshot = historical
            ? BuildSnapshot(PriorSnapshotId, enablePublicNetworkAccess: false, terraformPublicNetworkAccess: null, inventoryRows: rows)
            : null;
        InMemorySecurityEvidencePathRepository paths = new();
        SeedPrivilegePath(paths);
        InMemoryOperationalSecurityFindingRepository findings = new();
        ScopeContext scope = CreateScope();
        IReadOnlyList<AzureInventoryChangeRecord> changes = wideningDiff
            ? [new() { ChangeId = ChangeId, CloudResourceId = StorageCloudResourceId,
                ChangeType = AzureInventoryChangeType.NetworkExposureChanged, Property = "enablePublicNetworkAccess",
                OldValue = "false", NewValue = "true" }]
            : [];
        FourRealityDriftEngine sut = CreateEngine(scope, currentSnapshot, priorSnapshot, changes, paths, findings);

        PrivilegePathEngineResult result = await sut.RunAsync(
            scope, CurrentSnapshotId, SecureNowArchitectConstants.SystemActorId, CancellationToken.None);

        result.Succeeded.Should().BeTrue();
        result.PathsDiscovered.Should().Be(expectedPaths);
        findings.StoredFindings.Should().HaveCount(expectedPaths);
    }

    [Fact]
    public async Task RunAsync_reads_disagreements_between_duplicate_arm_rows_before_topology_deduplication()
    {
        AzureInventorySnapshotDetailReadModel currentSnapshot = BuildSnapshot(
            CurrentSnapshotId, enablePublicNetworkAccess: true, terraformPublicNetworkAccess: "disabled",
            conflictingDuplicateResource: true);
        InMemorySecurityEvidencePathRepository paths = new();
        SeedPrivilegePath(paths);
        InMemoryOperationalSecurityFindingRepository findings = new();
        ScopeContext scope = CreateScope();
        FourRealityDriftEngine sut = CreateEngine(scope, currentSnapshot, null, [], paths, findings);

        PrivilegePathEngineResult result = await sut.RunAsync(
            scope, CurrentSnapshotId, SecureNowArchitectConstants.SystemActorId, CancellationToken.None);

        result.Succeeded.Should().BeTrue();
        result.PathsDiscovered.Should().Be(0);
        findings.StoredFindings.Should().BeEmpty();
    }

    [Fact]
    public async Task RunAsync_uses_later_diagram_reconciliation_after_json_null()
    {
        ScopeContext scope = CreateScope();
        AzureInventorySnapshotDetailReadModel currentSnapshot = BuildSnapshot(
            CurrentSnapshotId,
            enablePublicNetworkAccess: true,
            terraformPublicNetworkAccess: null);
        InMemorySecurityEvidencePathRepository pathRepository = new();
        SeedPrivilegePath(pathRepository);

        InMemoryOperationalSecurityFindingRepository findingRepository = new();
        DiagramInfrastructureReconciliationResult validReconciliation = new()
        {
            SnapshotId = CurrentSnapshotId,
            Rows =
            [
                new DiagramInfrastructureCorrespondenceRow
                {
                    CloudResourceId = StorageCloudResourceId,
                    DiagramNodeLabel = "SQL (private endpoint only)",
                },
            ],
        };
        FourRealityDriftEngine sut = CreateEngine(
            scope,
            currentSnapshot,
            priorSnapshot: null,
            diffChanges: [],
            pathRepository,
            findingRepository,
            reconciliationRecords:
            [
                new ArchitectureDiagramReconciliationPersistRecord { ResultJson = "null" },
                new ArchitectureDiagramReconciliationPersistRecord
                {
                    ResultJson = JsonSerializer.Serialize(validReconciliation, new JsonSerializerOptions(JsonSerializerDefaults.Web)),
                },
            ]);

        PrivilegePathEngineResult result = await sut.RunAsync(
            scope,
            CurrentSnapshotId,
            SecureNowArchitectConstants.SystemActorId,
            CancellationToken.None);

        result.Succeeded.Should().BeTrue();
        result.PathsDiscovered.Should().Be(1);
        findingRepository.StoredFindings.Should().ContainSingle();
    }

    private static void SeedPrivilegePath(InMemorySecurityEvidencePathRepository pathRepository)
    {
        DateTime utcNow = DateTime.UtcNow;
        List<SecurityEvidencePathHopRecord> hops =
        [
            new SecurityEvidencePathHopRecord
            {
                HopRowId = Guid.NewGuid(),
                PathId = SourcePathId,
                TenantId = TenantId,
                HopOrdinal = 1,
                FromNodeId = "principal:owner",
                ToNodeId = StorageArm,
                EdgeType = GraphEdgeTypes.CanWrite,
                ProvenanceKind = ProvenanceKind.ObservedFact,
                HopConfidenceBand = PathConfidenceBand.Confirmed,
                EvidenceReference = "test:write",
                CloudResourceId = StorageCloudResourceId,
            },
        ];

        SecurityEvidencePathRecord header = new()
        {
            PathId = SourcePathId,
            TenantId = TenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
            SnapshotId = CurrentSnapshotId,
            PathKind = PathKind.Privilege,
            PathConfidenceBand = PathConfidenceBand.Confirmed,
            CreatedUtc = utcNow,
            UpdatedUtc = utcNow,
        };

        SecurityEvidencePathGuard.ValidatedPath validated =
            SecurityEvidencePathGuard.ValidateAndMaterialize(header, hops);

        pathRepository.StoredPaths.Add(validated.Path);
        pathRepository.StoredHops.AddRange(validated.Hops);
    }

    private static FourRealityDriftEngine CreateEngine(
        ScopeContext scope,
        AzureInventorySnapshotDetailReadModel currentSnapshot,
        AzureInventorySnapshotDetailReadModel? priorSnapshot,
        IReadOnlyList<AzureInventoryChangeRecord> diffChanges,
        InMemorySecurityEvidencePathRepository pathRepository,
        InMemoryOperationalSecurityFindingRepository findingRepository,
        IReadOnlyList<ArchitectureDiagramReconciliationPersistRecord>? reconciliationRecords = null)
    {
        Mock<IAzureInventorySnapshotRepository> snapshotRepository = new();
        snapshotRepository
            .Setup(repository => repository.TryGetSnapshotDetailAsync(scope, CurrentSnapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(currentSnapshot);

        if (priorSnapshot is not null)
        {
            snapshotRepository
                .Setup(repository => repository.TryGetPriorMaterializedSnapshotIdAsync(
                    scope,
                    SubscriptionId,
                    CurrentSnapshotId,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(PriorSnapshotId);

            snapshotRepository
                .Setup(repository => repository.ListResourcesAndPropertiesByCloudResourceIdsAsync(
                    scope,
                    PriorSnapshotId,
                    It.IsAny<IReadOnlyList<Guid>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((priorSnapshot.Resources, priorSnapshot.Properties));
        }

        Mock<IAzureInventoryDiffRepository> diffRepository = new();

        if (priorSnapshot is not null)
        {
            diffRepository
                .Setup(repository => repository.TryGetBySnapshotPairAsync(
                    scope,
                    PriorSnapshotId,
                    CurrentSnapshotId,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new AzureInventoryDiffSummaryRecord
                {
                    DiffId = DiffId,
                    SnapshotAId = PriorSnapshotId,
                    SnapshotBId = CurrentSnapshotId,
                    SubscriptionId = SubscriptionId,
                });

            diffRepository
                .Setup(repository => repository.ListChangesByDiffIdAndCloudResourceIdsAsync(
                    scope,
                    DiffId,
                    It.IsAny<IReadOnlyList<Guid>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(diffChanges);
        }

        Mock<IArchitectureDiagramReconciliationRepository> reconciliationRepository = new();
        reconciliationRepository
            .Setup(repository => repository.ListBySnapshotAsync(scope.TenantId, CurrentSnapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reconciliationRecords ?? []);

        OperationalSecurityFindingIngestService ingestService = CreateIngestService(findingRepository);

        return new FourRealityDriftEngine(
            snapshotRepository.Object,
            diffRepository.Object,
            reconciliationRepository.Object,
            pathRepository,
            ingestService,
            NullLogger<FourRealityDriftEngine>.Instance);
    }

    private static OperationalSecurityFindingIngestService CreateIngestService(
        InMemoryOperationalSecurityFindingRepository repository)
    {
        Mock<IAuditService> auditService = new();
        auditService
            .Setup(service => service.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        return new OperationalSecurityFindingIngestService(
            repository,
            auditService.Object,
            new InMemoryArchLucidUnitOfWorkFactory(),
            NullLogger<OperationalSecurityFindingIngestService>.Instance);
    }

    private static AzureInventorySnapshotDetailReadModel BuildSnapshot(
        Guid snapshotId,
        bool enablePublicNetworkAccess,
        string? terraformPublicNetworkAccess,
        IReadOnlyList<(string Key, string Value, bool IsRedacted)>? inventoryRows = null,
        bool conflictingDuplicateResource = false)
    {
        Guid storageRowId = Guid.NewGuid();
        inventoryRows ??= [("enablePublicNetworkAccess", enablePublicNetworkAccess ? "true" : "false", false)];
        List<AzureInventoryResourcePropertyReadModel> properties = inventoryRows
            .Select(row => new AzureInventoryResourcePropertyReadModel
            {
                ResourceRowId = storageRowId, PropertyKey = row.Key, PropertyValue = row.Value, IsRedacted = row.IsRedacted,
            })
            .ToList();

        if (!string.IsNullOrWhiteSpace(terraformPublicNetworkAccess))
        {
            properties.Add(new AzureInventoryResourcePropertyReadModel
            {
                ResourceRowId = storageRowId,
                PropertyKey = "tf.public_network_access",
                PropertyValue = terraformPublicNetworkAccess,
            });
        }

        List<AzureInventoryResourceRecord> resources = [Resource(storageRowId, StorageArm)];
        if (conflictingDuplicateResource)
        {
            Guid duplicateRowId = Guid.NewGuid();
            resources.Add(Resource(duplicateRowId, StorageArm.ToUpperInvariant()));
            properties.AddRange(properties.Select(row => new AzureInventoryResourcePropertyReadModel
            {
                ResourceRowId = duplicateRowId, PropertyKey = row.PropertyKey, PropertyValue = row.PropertyValue,
                IsRedacted = row.IsRedacted,
            }).ToArray());
            properties.Add(new() { ResourceRowId = storageRowId, PropertyKey = "publicNetworkAccess", PropertyValue = "Enabled" });
            properties.Add(new() { ResourceRowId = duplicateRowId, PropertyKey = "publicNetworkAccess", PropertyValue = "Disabled" });
        }

        return new AzureInventorySnapshotDetailReadModel
        {
            Header = new AzureInventorySnapshotRecord
            {
                SnapshotId = snapshotId,
                TenantId = TenantId,
                WorkspaceId = WorkspaceId,
                ProjectId = ProjectId,
                SubscriptionId = SubscriptionId,
                CaptureStatus = AzureInventoryCaptureStatus.Succeeded,
            },
            Resources = resources,
            Properties = properties,
        };

        AzureInventoryResourceRecord Resource(Guid rowId, string armId) => new()
        {
            ResourceRowId = rowId,
            SnapshotId = snapshotId,
            TenantId = TenantId,
            AzureResourceId = armId,
            ResourceType = "Microsoft.Storage/storageAccounts",
            CloudResourceId = StorageCloudResourceId,
        };
    }

    private static ScopeContext CreateScope() =>
        new()
        {
            TenantId = TenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
        };

    private sealed class InMemorySecurityEvidencePathRepository : ISecurityEvidencePathRepository
    {
        public List<SecurityEvidencePathRecord> StoredPaths { get; } = [];

        public List<SecurityEvidencePathHopRecord> StoredHops { get; } = [];

        public Task<SecurityEvidencePathRecord?> TryGetByIdAsync(
            Guid tenantId,
            Guid pathId,
            CancellationToken cancellationToken = default)
        {
            SecurityEvidencePathRecord? match = StoredPaths.FirstOrDefault(path =>
                path.TenantId == tenantId && path.PathId == pathId);

            return Task.FromResult(match);
        }

        public Task<SecurityEvidencePathRecord?> TryGetByCanonicalHashAsync(
            Guid tenantId,
            Guid snapshotId,
            byte[] canonicalHopHashSha256,
            CancellationToken cancellationToken = default)
            => Task.FromResult<SecurityEvidencePathRecord?>(null);

        public Task<IReadOnlyList<SecurityEvidencePathHopRecord>> ListHopsByPathAsync(
            Guid tenantId,
            Guid pathId,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyList<SecurityEvidencePathHopRecord> hops = StoredHops
                .Where(hop => hop.TenantId == tenantId && hop.PathId == pathId)
                .OrderBy(static hop => hop.HopOrdinal)
                .ToList();

            return Task.FromResult(hops);
        }

        public Task<SecurityEvidencePathInsertResult> InsertIfNotExistsAsync(
            SecurityEvidencePathRecord pathHeader,
            IReadOnlyList<SecurityEvidencePathHopRecord> hops,
            CancellationToken cancellationToken = default)
        {
            SecurityEvidencePathGuard.ValidatedPath validated =
                SecurityEvidencePathGuard.ValidateAndMaterialize(pathHeader, hops);

            SecurityEvidencePathRecord? existing = StoredPaths.FirstOrDefault(path =>
                path.TenantId == validated.Path.TenantId
                && path.SnapshotId == validated.Path.SnapshotId
                && path.CanonicalHopHashSha256.SequenceEqual(validated.Path.CanonicalHopHashSha256));

            if (existing is not null)
            {
                return Task.FromResult(new SecurityEvidencePathInsertResult
                {
                    PathId = existing.PathId,
                    Created = false,
                });
            }

            StoredPaths.Add(validated.Path);
            StoredHops.AddRange(validated.Hops);

            return Task.FromResult(new SecurityEvidencePathInsertResult
            {
                PathId = validated.Path.PathId,
                Created = true,
            });
        }

        public Task<(IReadOnlyList<SecurityEvidencePathRecord> Items, int TotalCount)> ListPagedAsync(
            Guid tenantId,
            Guid workspaceId,
            Guid projectId,
            SecurityEvidencePathListFilter filter,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default)
            => Task.FromResult<(IReadOnlyList<SecurityEvidencePathRecord>, int)>(([], 0));

        public Task<IReadOnlyList<SecurityEvidencePathRecord>> ListBySnapshotAsync(
            ProjectSnapshotScopeKey scope,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyList<SecurityEvidencePathRecord> paths = StoredPaths
                .Where(path =>
                    path.TenantId == scope.TenantId
                    && path.WorkspaceId == scope.WorkspaceId
                    && path.ProjectId == scope.ProjectId
                    && path.SnapshotId == scope.SnapshotId)
                .ToList();

            return Task.FromResult(paths);
        }
    }

    private sealed class InMemoryOperationalSecurityFindingRepository : IOperationalSecurityFindingRepository
    {
        public List<OperationalSecurityFindingRecord> StoredFindings { get; } = [];

        public Task<OperationalSecurityFindingRecord?> TryGetByNaturalKeyAsync(
            Guid tenantId,
            CloudProvider provider,
            string sourceSystem,
            string sourceFindingId,
            CancellationToken cancellationToken = default)
        {
            OperationalSecurityFindingRecord? match = StoredFindings.FirstOrDefault(finding =>
                finding.TenantId == tenantId
                && finding.Provider == provider
                && finding.SourceSystem == sourceSystem
                && finding.SourceFindingId == sourceFindingId);

            return Task.FromResult(match);
        }

        public Task<OperationalSecurityFindingRecord?> TryGetByIdAsync(
            Guid tenantId,
            Guid findingId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<OperationalSecurityFindingRecord?>(null);

        public Task<IReadOnlyList<OperationalSecurityFindingRecord>> ListByTenantAsync(
            Guid tenantId,
            OperationalSecurityFindingStatus? status,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<OperationalSecurityFindingRecord>>(StoredFindings);

        public Task<(IReadOnlyList<OperationalSecurityFindingRecord> Items, int TotalCount)> ListByCloudResourceIdPagedAsync(
            Guid tenantId,
            Guid cloudResourceId,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default)
            => Task.FromResult<(IReadOnlyList<OperationalSecurityFindingRecord>, int)>(([], 0));

        public Task<IReadOnlyList<Guid>> ListFindingIdsByPathIdAsync(
            Guid tenantId,
            Guid pathId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Guid>>([]);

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
        {
            StoredFindings.Add(finding);

            return Task.CompletedTask;
        }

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
