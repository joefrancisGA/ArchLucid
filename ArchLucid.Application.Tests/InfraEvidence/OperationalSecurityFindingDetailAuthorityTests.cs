using ArchLucid.Application.InfraEvidence.OperationalSecurityFindings;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.TestSupport.InfraEvidence;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class OperationalSecurityFindingDetailAuthorityTests
{
    private static readonly Guid TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid WorkspaceId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid ProjectId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid PathId = Guid.Parse("55555555-5555-5555-5555-555555555555");

    [Fact]
    public async Task TryGetDetailAsync_includes_state_aware_path_authority_when_cited_path_has_hops()
    {
        Guid findingId = Guid.NewGuid();
        OperationalSecurityFindingRecord finding = CreateFinding(findingId, PathId);

        Mock<IOperationalSecurityFindingRepository> findingRepository = new();
        findingRepository
            .Setup(item => item.TryGetByIdInScopeAsync(It.IsAny<ProjectScopeKey>(), findingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(finding);
        findingRepository
            .Setup(item => item.ListMetadataByFindingAsync(TenantId, findingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        findingRepository
            .Setup(item => item.ListObservationsByFindingAsync(TenantId, findingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        Fnd155SamplePathRepository pathRepository = Fnd155SamplePathRepository.CreateWithSamplePath();

        OperationalSecurityFindingIngestService sut = OperationalSecurityFindingIngestTestFactory.Create(
            findingRepository.Object,
            pathRepository);

        OperationalSecurityFindingDetailResult detail = await sut.TryGetDetailAsync(CreateScope(), findingId);

        detail.Succeeded.Should().BeTrue();
        detail.StateAwarePathAuthority.Should().NotBeNull();
        detail.StateAwarePathAuthority!.AuthorizesExecution.Should().BeFalse();
        detail.StateAwarePathAuthority.SuppressAuthoritativeExposureClaims.Should().BeTrue();
    }

    private static ScopeContext CreateScope() =>
        new()
        {
            TenantId = TenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
        };

    private static OperationalSecurityFindingRecord CreateFinding(Guid findingId, Guid pathId) =>
        new()
        {
            FindingId = findingId,
            TenantId = TenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
            SourceFindingId = "finding-authority",
            Provider = CloudProvider.Azure,
            SourceSystem = "test",
            Status = OperationalSecurityFindingStatus.Open,
            PathId = pathId,
            CreatedUtc = DateTime.UtcNow,
            UpdatedUtc = DateTime.UtcNow,
        };

    private sealed class Fnd155SamplePathRepository : ISecurityEvidencePathRepository
    {
        public Dictionary<Guid, SecurityEvidencePathRecord> StoredPaths { get; } = [];

        public Dictionary<Guid, List<SecurityEvidencePathHopRecord>> StoredHops { get; } = [];

        public static Fnd155SamplePathRepository CreateWithSamplePath()
        {
            Fnd155SamplePathRepository repository = new();
            DateTime utcNow = DateTime.UtcNow;
            List<SecurityEvidencePathHopRecord> hops =
            [
                new SecurityEvidencePathHopRecord
                {
                    HopRowId = Guid.NewGuid(),
                    PathId = PathId,
                    TenantId = TenantId,
                    HopOrdinal = 1,
                    FromNodeId = "principal:user",
                    ToNodeId = "resource:sa1",
                    EdgeType = GraphEdgeTypes.CanRead,
                    ProvenanceKind = ProvenanceKind.ObservedFact,
                    HopConfidenceBand = PathConfidenceBand.Probable,
                    EvidenceReference = "test",
                },
            ];

            SecurityEvidencePathRecord header = new()
            {
                PathId = PathId,
                TenantId = TenantId,
                WorkspaceId = WorkspaceId,
                ProjectId = ProjectId,
                SnapshotId = Guid.NewGuid(),
                PathKind = PathKind.Privilege,
                PathConfidenceBand = PathConfidenceBand.Probable,
                CreatedUtc = utcNow,
                UpdatedUtc = utcNow,
            };

            SecurityEvidencePathGuard.ValidatedPath validated =
                SecurityEvidencePathGuard.ValidateAndMaterialize(header, hops);

            repository.StoredPaths[PathId] = validated.Path;
            repository.StoredHops[PathId] = validated.Hops.ToList();

            return repository;
        }

        public Task<SecurityEvidencePathRecord?> TryGetByIdAsync(
            Guid tenantId,
            Guid pathId,
            CancellationToken cancellationToken = default)
        {
            if (!StoredPaths.TryGetValue(pathId, out SecurityEvidencePathRecord? path) || path.TenantId != tenantId)
            {
                return Task.FromResult<SecurityEvidencePathRecord?>(null);
            }

            return Task.FromResult<SecurityEvidencePathRecord?>(path);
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
            if (!StoredHops.TryGetValue(pathId, out List<SecurityEvidencePathHopRecord>? hops))
            {
                return Task.FromResult<IReadOnlyList<SecurityEvidencePathHopRecord>>([]);
            }

            return Task.FromResult<IReadOnlyList<SecurityEvidencePathHopRecord>>(hops);
        }

        public Task<SecurityEvidencePathInsertResult> InsertIfNotExistsAsync(
            SecurityEvidencePathRecord pathHeader,
            IReadOnlyList<SecurityEvidencePathHopRecord> hops,
            CancellationToken cancellationToken = default)
            => Task.FromResult(new SecurityEvidencePathInsertResult { PathId = pathHeader.PathId, Created = true });

        public Task<(IReadOnlyList<SecurityEvidencePathRecord> Items, int TotalCount)> ListPagedAsync(
            Guid tenantId,
            Guid workspaceId,
            Guid projectId,
            SecurityEvidencePathListFilter filter,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default)
            => Task.FromResult<(IReadOnlyList<SecurityEvidencePathRecord> Items, int TotalCount)>(([], 0));

        public Task<IReadOnlyList<SecurityEvidencePathRecord>> ListBySnapshotAsync(
            ProjectSnapshotScopeKey scope,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<SecurityEvidencePathRecord>>([]);
    }
}