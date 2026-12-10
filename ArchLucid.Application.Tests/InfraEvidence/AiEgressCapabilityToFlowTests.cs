using ArchLucid.Application.InfraEvidence.OperationalSecurityFindings;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.Audit;
using ArchLucid.Core.InfraEvidence;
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
public sealed class AiEgressCapabilityToFlowTests
{
    private static readonly Guid WorkspaceId = Guid.Parse("a1890002-0002-4002-8002-000000000189");
    private static readonly Guid ProjectId = Guid.Parse("a1890003-0003-4003-8003-000000000189");

    [Fact]
    public void Private_sql_only_ai_path_is_not_tagged_as_ai_egress()
    {
        AzureInventorySnapshotDetailReadModel snapshot = AiAgentExposureSyntheticSnapshots.ReadReachFromAiWorkloadIdentity();
        IReadOnlyList<CapabilityToFlowCandidate> candidates =
            CapabilityToFlowEnumerator.Enumerate(snapshot, new PrivilegePathEngineOptions());

        CapabilityToFlowCandidate candidate = candidates.Should().ContainSingle().Subject;

        AiEgressCapabilityToFlowMatcher.ShouldTagOperationalFinding(candidate, snapshot).Should().BeFalse();
    }

    [Fact]
    public void Ai_workload_search_reader_with_egress_is_tagged()
    {
        AzureInventorySnapshotDetailReadModel snapshot =
            AiAgentExposureSyntheticSnapshots.AiWorkloadSearchReadWithUnrestrictedEgress();

        IReadOnlyList<CapabilityToFlowCandidate> candidates =
            CapabilityToFlowEnumerator.Enumerate(snapshot, new PrivilegePathEngineOptions());

        CapabilityToFlowCandidate candidate = candidates.Should().ContainSingle().Subject;

        candidate.HasUnrestrictedEgressHop.Should().BeTrue();
        AiEgressCapabilityToFlowMatcher.ShouldTagOperationalFinding(candidate, snapshot).Should().BeTrue();
    }

    [Fact]
    public async Task Capability_engine_emits_ai_egress_metadata_and_may_reach_copy()
    {
        ScopeContext scope = CreateScope();
        AzureInventorySnapshotDetailReadModel snapshot =
            AiAgentExposureSyntheticSnapshots.AiWorkloadSearchReadWithUnrestrictedEgress();

        TestFindingRepository findingRepository = new();
        CapabilityToFlowEngine engine = CreateCapabilityEngine(snapshot, scope, findingRepository);

        PrivilegePathEngineResult result = await engine.RunAsync(
            scope,
            AiAgentExposureSyntheticSnapshots.PinnedSnapshotId,
            SecureNowArchitectConstants.SystemActorId,
            CancellationToken.None);

        result.Succeeded.Should().BeTrue();

        OperationalSecurityFindingRecord finding = findingRepository.StoredFindings
            .Should()
            .ContainSingle(f => !string.IsNullOrEmpty(f.Title) && f.Title.Contains("AI egress exposure", StringComparison.OrdinalIgnoreCase))
            .Subject;

        findingRepository.StoredMetadata.Should().Contain(row =>
            row.FindingId == finding.FindingId
            && row.MetadataKey == SecureNowArchitectConstants.AiEgressExposureMetadataKey
            && row.MetadataValue == "true");

        CapabilityToFlowCopyGuard.IsHonestCopy(finding.Title).Should().BeTrue();
        CapabilityToFlowCopyGuard.IsHonestCopy(finding.Description).Should().BeTrue();
        finding.Description!.ToLowerInvariant().Should().Contain("may reach");
        finding.Description.ToLowerInvariant().Should().Contain("not observed traffic");
    }

    [Fact]
    public void Log_analytics_is_an_egress_destination()
    {
        AiEgressDestinationClassifier.IsEgressDestination("Microsoft.OperationalInsights/workspaces")
            .Should().BeTrue();
    }

    private static ScopeContext CreateScope() =>
        new()
        {
            TenantId = AiAgentExposureSyntheticSnapshots.PinnedTenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
        };

    private static CapabilityToFlowEngine CreateCapabilityEngine(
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

        Mock<ISecurityEvidencePathRepository> paths = new();
        paths.Setup(repository => repository.InsertIfNotExistsAsync(
                It.IsAny<SecurityEvidencePathRecord>(),
                It.IsAny<IReadOnlyList<SecurityEvidencePathHopRecord>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((SecurityEvidencePathRecord path, IReadOnlyList<SecurityEvidencePathHopRecord> _, CancellationToken _) =>
                new SecurityEvidencePathInsertResult
                {
                    PathId = path.PathId != Guid.Empty ? path.PathId : Guid.NewGuid(),
                    Created = true,
                });

        paths.Setup(repository => repository.TryGetByIdAsync(
                scope.TenantId,
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid _, Guid pathId, CancellationToken _) => new SecurityEvidencePathRecord
            {
                PathId = pathId,
                CanonicalHopHashSha256 = [1, 2, 3],
            });

        Mock<IAuditService> auditService = new();
        auditService
            .Setup(service => service.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        OperationalSecurityFindingIngestService ingestService = new(
            findingRepository,
            OperationalSecurityFindingIngestTestFactory.EmptyPathRepository(),
            ArchLucid.TestSupport.InfraEvidence.SecurityEvidencePathSearchCoverageTestDoubles.Empty(),
            auditService.Object,
            new InMemoryArchLucidUnitOfWorkFactory(),
            NullLogger<OperationalSecurityFindingIngestService>.Instance);

        return new CapabilityToFlowEngine(
            snapshots.Object,
            paths.Object,
            ingestService,
            NullLogger<CapabilityToFlowEngine>.Instance);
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
            CancellationToken cancellationToken = default) =>
            Task.FromResult<OperationalSecurityFindingRecord?>(null);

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