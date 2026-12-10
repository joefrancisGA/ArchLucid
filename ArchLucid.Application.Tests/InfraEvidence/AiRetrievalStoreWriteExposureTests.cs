using ArchLucid.Application.InfraEvidence.OperationalSecurityFindings;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Core.Audit;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.Scoping;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Transactions;
using ArchLucid.TestSupport.InfraEvidence;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class AiRetrievalStoreWriteExposureTests
{
    private static readonly Guid WorkspaceId = Guid.Parse("a1880002-0002-4002-8002-000000000188");
    private static readonly Guid ProjectId = Guid.Parse("a1880003-0003-4003-8003-000000000188");

    [Fact]
    public void Write_to_unlinked_storage_is_not_retrieval_store_write()
    {
        AzureInventorySnapshotDetailReadModel snapshot =
            AiAgentExposureSyntheticSnapshots.UnlinkedStorageWriteViaManagedIdentity();

        PrivilegePathCandidate candidate = WriteCandidate(AiAgentExposureSyntheticSnapshots.StorageArm);

        AiRetrievalStoreWriteExposureMatcher.IsRetrievalStoreWritePath(candidate, snapshot).Should().BeFalse();
    }

    [Fact]
    public void Write_to_search_linked_storage_is_retrieval_store_write()
    {
        AzureInventorySnapshotDetailReadModel snapshot =
            AiAgentExposureSyntheticSnapshots.LinkedBackingStorageWriteViaManagedIdentity();

        PrivilegePathCandidate candidate = WriteCandidate(AiAgentExposureSyntheticSnapshots.StorageArm);

        AiRetrievalStoreWriteExposureMatcher.IsRetrievalStoreWritePath(candidate, snapshot).Should().BeTrue();
    }

    [Fact]
    public void Search_write_without_index_acl_marks_insufficient_evidence()
    {
        AzureInventorySnapshotDetailReadModel snapshot =
            AiAgentExposureSyntheticSnapshots.SearchWriteViaManagedIdentity();

        PrivilegePathCandidate candidate = WriteCandidate(AiAgentExposureSyntheticSnapshots.SearchArm);

        AiRetrievalStoreSearchIndexAclEvidence.RequiresInsufficientEvidenceForRetrievalWrite(snapshot, candidate)
            .Should().BeTrue();
    }

    [Fact]
    public void Search_write_with_auth_property_does_not_mark_insufficient_evidence()
    {
        AzureInventorySnapshotDetailReadModel snapshot =
            AiAgentExposureSyntheticSnapshots.SearchWriteWithIndexAclEvidence();

        PrivilegePathCandidate candidate = WriteCandidate(AiAgentExposureSyntheticSnapshots.SearchArm);

        AiRetrievalStoreSearchIndexAclEvidence.RequiresInsufficientEvidenceForRetrievalWrite(snapshot, candidate)
            .Should().BeFalse();
    }

    [Fact]
    public async Task Privilege_engine_tags_retrieval_write_and_acl_insufficient_metadata()
    {
        ScopeContext scope = CreateScope();
        AzureInventorySnapshotDetailReadModel snapshot =
            AiAgentExposureSyntheticSnapshots.SearchWriteViaManagedIdentity();

        TestFindingRepository findingRepository = new();
        PrivilegePathEngine engine = CreatePrivilegeEngine(snapshot, scope, findingRepository);

        PrivilegePathEngineResult result = await engine.RunAsync(
            scope,
            AiAgentExposureSyntheticSnapshots.PinnedSnapshotId,
            SecureNowArchitectConstants.SystemActorId,
            CancellationToken.None);

        result.Succeeded.Should().BeTrue();
        findingRepository.StoredFindings.Should().NotBeEmpty();

        OperationalSecurityFindingRecord finding = findingRepository.StoredFindings
            .Should()
            .ContainSingle(f => !string.IsNullOrEmpty(f.Title) && f.Title.Contains("Retrieval store write exposure", StringComparison.OrdinalIgnoreCase))
            .Subject;

        findingRepository.StoredMetadata.Should().Contain(row =>
            row.FindingId == finding.FindingId
            && row.MetadataKey == SecureNowArchitectConstants.AiRetrievalStoreWriteExposureMetadataKey
            && row.MetadataValue == "true");

        findingRepository.StoredMetadata.Should().Contain(row =>
            row.FindingId == finding.FindingId
            && row.MetadataKey == SecureNowArchitectConstants.AiRetrievalStoreIndexAclInsufficientMetadataKey
            && row.MetadataValue == "true");

        finding.Description!.ToLowerInvariant().Should().Contain("integrity cannot be attested");
    }

    private static PrivilegePathCandidate WriteCandidate(string targetArm)
    {
        return new PrivilegePathCandidate
        {
            Hops =
            [
                new PrivilegePathEdge
                {
                    FromNodeId = AzureInventoryPrincipalNodeId.Format(AiAgentExposureSyntheticSnapshots.ManagedIdentityPrincipalId),
                    ToNodeId = targetArm,
                    EdgeType = GraphEdgeTypes.CanWrite,
                    ProvenanceKind = ProvenanceKind.DerivedFact,
                },
            ],
            TerminalScopeNodeId = targetArm,
        };
    }

    private static ScopeContext CreateScope() =>
        new()
        {
            TenantId = AiAgentExposureSyntheticSnapshots.PinnedTenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
        };

    private static PrivilegePathEngine CreatePrivilegeEngine(
        AzureInventorySnapshotDetailReadModel snapshot,
        ScopeContext scope,
        TestFindingRepository findingRepository)
    {
        Mock<IAzureInventorySnapshotRepository> snapshots = new();
        snapshots.Setup(repository => repository.TryGetSnapshotDetailAsync(
                scope,
                AiAgentExposureSyntheticSnapshots.PinnedSnapshotId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(snapshot);

        return new PrivilegePathEngine(
            snapshots.Object,
            CreatePathRepositoryMock(),
            CreateIngestService(findingRepository),
            new NoOpSecurityAssetAssertionRepository(),
            NullLogger<PrivilegePathEngine>.Instance,
            new NoOpSecurityEvidencePathSearchCoverageRepository());
    }

    private static ISecurityEvidencePathRepository CreatePathRepositoryMock()
    {
        Mock<ISecurityEvidencePathRepository> paths = new();
        paths.Setup(repository => repository.InsertBatchIfNotExistsAsync(
                It.IsAny<IReadOnlyList<SecurityEvidencePathWithHops>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<SecurityEvidencePathWithHops> writes, CancellationToken _) =>
                (IReadOnlyList<SecurityEvidencePathInsertResult>)writes.Select(write => new SecurityEvidencePathInsertResult
                {
                    PathId = write.Path.PathId != Guid.Empty ? write.Path.PathId : Guid.NewGuid(),
                    Created = true,
                }).ToList());

        return paths.Object;
    }

    private static OperationalSecurityFindingIngestService CreateIngestService(TestFindingRepository repository)
    {
        Mock<IAuditService> auditService = new();
        auditService
            .Setup(service => service.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        return new OperationalSecurityFindingIngestService(
            repository,
            OperationalSecurityFindingIngestTestFactory.EmptyPathRepository(),
            ArchLucid.TestSupport.InfraEvidence.SecurityEvidencePathSearchCoverageTestDoubles.Empty(),
            auditService.Object,
            new InMemoryArchLucidUnitOfWorkFactory(),
            NullLogger<OperationalSecurityFindingIngestService>.Instance);
    }

    private sealed class TestFindingRepository : IOperationalSecurityFindingRepository
    {
        public List<OperationalSecurityFindingRecord> StoredFindings { get; } = [];
        public List<OperationalSecurityFindingMetadataRecord> StoredMetadata { get; } = [];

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
            CancellationToken cancellationToken = default) =>
            Task.FromResult<OperationalSecurityFindingRecord?>(null);

        public Task<IReadOnlyList<OperationalSecurityFindingRecord>> ListByTenantAsync(
            Guid tenantId,
            OperationalSecurityFindingStatus? status,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<OperationalSecurityFindingRecord>>(StoredFindings.ToList());

        public Task<(IReadOnlyList<OperationalSecurityFindingRecord> Items, int TotalCount)> ListByCloudResourceIdPagedAsync(
            Guid tenantId,
            Guid cloudResourceId,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<(IReadOnlyList<OperationalSecurityFindingRecord> Items, int TotalCount)>(([], 0));

        public Task<IReadOnlyList<Guid>> ListFindingIdsByPathIdAsync(
            Guid tenantId,
            Guid pathId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Guid>>([]);

        public Task<IReadOnlyList<OperationalSecurityFindingMetadataRecord>> ListMetadataByFindingAsync(
            Guid tenantId,
            Guid findingId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<OperationalSecurityFindingMetadataRecord>>([]);

        public Task<IReadOnlyList<OperationalSecurityFindingObservationRecord>> ListObservationsByFindingAsync(
            Guid tenantId,
            Guid findingId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<OperationalSecurityFindingObservationRecord>>([]);

        public Task InsertAsync(
            OperationalSecurityFindingRecord finding,
            IReadOnlyList<OperationalSecurityFindingMetadataRecord> metadata,
            OperationalSecurityFindingObservationRecord observation,
            CancellationToken cancellationToken = default,
            System.Data.IDbConnection? connection = null,
            System.Data.IDbTransaction? transaction = null)
        {
            StoredFindings.Add(finding);
            StoredMetadata.AddRange(metadata);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(
            OperationalSecurityFindingRecord finding,
            IReadOnlyList<OperationalSecurityFindingMetadataRecord> metadata,
            OperationalSecurityFindingObservationRecord? observation,
            CancellationToken cancellationToken = default,
            System.Data.IDbConnection? connection = null,
            System.Data.IDbTransaction? transaction = null) =>
            Task.CompletedTask;
    }
}