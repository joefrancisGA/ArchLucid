using ArchLucid.Application.InfraEvidence;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class SecurityEvidencePathRankSummaryAuthorityEnricherTests
{
    private static readonly Guid TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid WorkspaceId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid ProjectId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid PathId = Guid.Parse("55555555-5555-5555-5555-555555555555");

    [Fact]
    public async Task EnrichAsync_attaches_state_aware_path_authority_when_hops_exist()
    {
        ProjectScopeKey scope = new ScopeContext
        {
            TenantId = TenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
        }.ToProjectScopeKey();
        InMemoryPathRepository pathRepository = CreateSamplePathRepository();
        SecurityEvidencePathRecord path = pathRepository.StoredPaths[PathId];
        SecurityEvidencePathRankSummaryResponse summary = new()
        {
            PathId = PathId,
            SnapshotId = path.SnapshotId,
            RankOrder = 1,
            RuleVersion = SecurityEvidencePathRankConstants.RuleVersion,
            ExplanationSummary = "sample",
            PathKind = path.PathKind.ToString(),
            PathConfidenceBand = path.PathConfidenceBand.ToString(),
            ComputedUtc = DateTime.UtcNow,
        };

        IReadOnlyList<SecurityEvidencePathRankSummaryResponse> enriched =
            await SecurityEvidencePathRankSummaryAuthorityEnricher.EnrichAsync(
                scope,
                new Dictionary<Guid, SecurityEvidencePathRecord> { [PathId] = path },
                [summary],
                pathRepository);

        enriched.Should().ContainSingle();
        AttackerSecurityStatePathAuthorityResponse authority = enriched[0].StateAwarePathAuthority!;
        authority.Should().NotBeNull();
        authority.AuthorizesExecution.Should().BeFalse();
        authority.SuppressAuthoritativeExposureClaims.Should().BeTrue();
    }

    [Fact]
    public async Task EnrichAsync_withheld_when_snapshot_search_coverage_hit_cap()
    {
        ProjectScopeKey scope = new ScopeContext
        {
            TenantId = TenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
        }.ToProjectScopeKey();
        InMemoryPathRepository pathRepository = CreateConfirmedPathRepository();
        SecurityEvidencePathRecord path = pathRepository.StoredPaths[PathId];
        SecurityEvidencePathRankSummaryResponse summary = new()
        {
            PathId = PathId,
            SnapshotId = path.SnapshotId,
            RankOrder = 1,
            RuleVersion = SecurityEvidencePathRankConstants.RuleVersion,
            ExplanationSummary = "sample",
            PathKind = path.PathKind.ToString(),
            PathConfidenceBand = PathConfidenceBand.Confirmed.ToString(),
            ComputedUtc = DateTime.UtcNow,
        };

        IReadOnlyList<SecurityEvidencePathSearchCoverageRecord> searchCoverage =
        [
            new SecurityEvidencePathSearchCoverageRecord
            {
                SearchCoverageId = Guid.NewGuid(),
                TenantId = TenantId,
                WorkspaceId = WorkspaceId,
                ProjectId = ProjectId,
                SnapshotId = path.SnapshotId,
                EngineName = "privilege-path",
                LimitKind = SecurityEvidencePathSearchLimitKind.MaxPaths,
                LimitValue = 50,
                PathsEmitted = 50,
                CreatedUtc = DateTime.UtcNow,
            },
        ];

        IReadOnlyList<SecurityEvidencePathRankSummaryResponse> enriched =
            await SecurityEvidencePathRankSummaryAuthorityEnricher.EnrichAsync(
                scope,
                new Dictionary<Guid, SecurityEvidencePathRecord> { [PathId] = path },
                [summary],
                pathRepository,
                searchCoverage);

        enriched[0].StateAwarePathAuthority!.SuppressAuthoritativeExposureClaims.Should().BeTrue();
        enriched[0].StateAwarePathAuthority!.ReportingGate.Should().Be(AttackerSecurityStatePathFeasibilityGateKind.Withhold);
    }

    private static InMemoryPathRepository CreateConfirmedPathRepository()
    {
        InMemoryPathRepository repository = new();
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
                HopConfidenceBand = PathConfidenceBand.Confirmed,
                EvidenceReference = "arm:role-definition:Reader",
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
            PathConfidenceBand = PathConfidenceBand.Confirmed,
            CreatedUtc = utcNow,
            UpdatedUtc = utcNow,
        };

        SecurityEvidencePathGuard.ValidatedPath validated =
            SecurityEvidencePathGuard.ValidateAndMaterialize(header, hops);

        repository.StoredPaths[PathId] = validated.Path;
        repository.StoredHops[PathId] = validated.Hops.ToList();

        return repository;
    }

    private static InMemoryPathRepository CreateSamplePathRepository()
    {
        InMemoryPathRepository repository = new();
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

    private sealed class InMemoryPathRepository : ISecurityEvidencePathRepository
    {
        public Dictionary<Guid, SecurityEvidencePathRecord> StoredPaths { get; } = [];

        public Dictionary<Guid, List<SecurityEvidencePathHopRecord>> StoredHops { get; } = [];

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