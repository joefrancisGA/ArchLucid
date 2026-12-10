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
public sealed class AttackerSecurityStateTraceQueryServiceTests
{
    private static readonly Guid TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly Guid PathId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly Guid SnapshotId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");

    [Fact]
    public async Task TryGetTraceAsync_projects_inventory_rbac_hops_with_met_conditions()
    {
        InventoryRbacPathRepository repository = InventoryRbacPathRepository.Create();
        AttackerSecurityStateTraceQueryService sut = new(repository, StubSearchCoverageRepository.Empty);

        AttackerSecurityStateTraceResponse? trace = await sut.TryGetTraceAsync(CreateScope(), PathId);

        trace.Should().NotBeNull();
        trace!.AuthorizesExecution.Should().BeFalse();
        trace.Transitions.Should().HaveCount(2);
        trace.Transitions[1].ConditionKind.Should().Be(AttackerSecurityStateConditionKind.Met);
    }

    [Fact]
    public async Task TryGetTraceEvaluationAsync_supported_for_inventory_rbac_chain()
    {
        InventoryRbacPathRepository repository = InventoryRbacPathRepository.Create();
        AttackerSecurityStateTraceQueryService sut = new(repository, StubSearchCoverageRepository.Empty);

        AttackerSecurityStateTraceEvaluationResponse? evaluation =
            await sut.TryGetTraceEvaluationAsync(CreateScope(), PathId);

        evaluation.Should().NotBeNull();
        evaluation!.AuthorizesExecution.Should().BeFalse();
        evaluation.ChainOutcomeKind.Should().Be(AttackerSecurityStateTransitionOutcomeKind.Supported);
    }

    [Fact]
    public async Task TryGetPathFeasibilityAsync_model_supported_at_terminal_inventory_hop()
    {
        InventoryRbacPathRepository repository = InventoryRbacPathRepository.Create();
        AttackerSecurityStateTraceQueryService sut = new(repository, StubSearchCoverageRepository.Empty);

        AttackerSecurityStatePathFeasibilityResponse? feasibility =
            await sut.TryGetPathFeasibilityAsync(CreateScope(), PathId);

        feasibility.Should().NotBeNull();
        feasibility!.AuthorizesExecution.Should().BeFalse();
        feasibility.Status.Should().Be(AttackerSecurityStatePathFeasibilityStatusKind.Feasible);
        feasibility.Gate.Should().Be(AttackerSecurityStatePathFeasibilityGateKind.ModelSupported);
    }

    [Fact]
    public async Task TryGetPathAuthorityGateAsync_allows_model_supported_reporting_for_inventory_chain()
    {
        InventoryRbacPathRepository repository = InventoryRbacPathRepository.Create();
        AttackerSecurityStateTraceQueryService sut = new(repository, StubSearchCoverageRepository.Empty);

        AttackerSecurityStatePathAuthorityResponse? authority =
            await sut.TryGetPathAuthorityGateAsync(CreateScope(), PathId, maxExpansions: 8);

        authority.Should().NotBeNull();
        authority!.AuthorizesExecution.Should().BeFalse();
        authority.ReportingGate.Should().Be(AttackerSecurityStatePathFeasibilityGateKind.ModelSupported);
        authority.SuppressAuthoritativeExposureClaims.Should().BeFalse();
    }

    [Fact]
    public async Task TryGetPathFeasibilityAsync_unknown_role_actions_hop_withholds_claim()
    {
        InventoryRbacPathRepository repository = InventoryRbacPathRepository.CreateWithUnknownRoleActionsHop();
        AttackerSecurityStateTraceQueryService sut = new(repository, StubSearchCoverageRepository.Empty);

        AttackerSecurityStatePathFeasibilityResponse? feasibility =
            await sut.TryGetPathFeasibilityAsync(CreateScope(), PathId);

        feasibility.Should().NotBeNull();
        feasibility!.AuthorizesExecution.Should().BeFalse();
        feasibility.Status.Should().Be(AttackerSecurityStatePathFeasibilityStatusKind.Unknown);
        feasibility.Gate.Should().Be(AttackerSecurityStatePathFeasibilityGateKind.Withhold);
    }

    [Fact]
    public async Task TryGetTraceAsync_adds_incomplete_local_view_when_snapshot_search_hit_cap()
    {
        InventoryRbacPathRepository repository = InventoryRbacPathRepository.Create();
        StubSearchCoverageRepository coverage = StubSearchCoverageRepository.WithMaxPathsCapReached(SnapshotId);
        AttackerSecurityStateTraceQueryService sut = new(repository, coverage);

        AttackerSecurityStateTraceResponse? trace = await sut.TryGetTraceAsync(CreateScope(), PathId);

        trace.Should().NotBeNull();
        trace!.TraceGaps.Should().Contain(AttackerSecurityStateTraceGapCodes.IncompleteLocalView);
    }

    [Fact]
    public async Task TryGetPathFeasibilityAsync_withholds_unknown_coverage_when_snapshot_search_hit_cap()
    {
        InventoryRbacPathRepository repository = InventoryRbacPathRepository.Create();
        StubSearchCoverageRepository coverage = StubSearchCoverageRepository.WithMaxPathsCapReached(SnapshotId);
        AttackerSecurityStateTraceQueryService sut = new(repository, coverage);

        AttackerSecurityStatePathFeasibilityResponse? feasibility =
            await sut.TryGetPathFeasibilityAsync(CreateScope(), PathId);

        feasibility.Should().NotBeNull();
        feasibility!.Status.Should().Be(AttackerSecurityStatePathFeasibilityStatusKind.Unknown);
        feasibility.ReasonCode.Should().Be("coverage");
        feasibility.Gate.Should().Be(AttackerSecurityStatePathFeasibilityGateKind.Withhold);
    }

    [Fact]
    public async Task TryGetBoundedReachabilityAsync_reuses_execution_when_incremental_context_matches()
    {
        InventoryRbacPathRepository repository = InventoryRbacPathRepository.Create();
        AttackerSecurityStateBoundedReachabilityIncrementalContext incrementalContext = new();
        AttackerSecurityStateTraceQueryService sut =
            new(repository, StubSearchCoverageRepository.Empty, incrementalContext);

        AttackerSecurityStateBoundedReachabilityResponse? first =
            await sut.TryGetBoundedReachabilityAsync(CreateScope(), PathId, maxExpansions: 8);

        AttackerSecurityStateBoundedReachabilityResponse? second =
            await sut.TryGetBoundedReachabilityAsync(CreateScope(), PathId, maxExpansions: 8);

        first.Should().NotBeNull();
        second.Should().NotBeNull();
        first!.PriorExecutionReused.Should().BeFalse();
        second!.PriorExecutionReused.Should().BeTrue();
    }

    [Fact]
    public async Task TryGetTraceAsync_returns_null_when_path_out_of_scope()
    {
        InventoryRbacPathRepository repository = InventoryRbacPathRepository.Create();
        AttackerSecurityStateTraceQueryService sut = new(repository, StubSearchCoverageRepository.Empty);

        ScopeContext wrongProject = new()
        {
            TenantId = TenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff"),
        };

        AttackerSecurityStateTraceResponse? trace = await sut.TryGetTraceAsync(wrongProject, PathId);

        trace.Should().BeNull();
    }

    private static ScopeContext CreateScope() =>
        new()
        {
            TenantId = TenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
        };

    private sealed class InventoryRbacPathRepository : ISecurityEvidencePathRepository
    {
        public SecurityEvidencePathRecord StoredPath { get; private init; } = null!;

        public IReadOnlyList<SecurityEvidencePathHopRecord> StoredHops { get; private init; } = [];

        public static InventoryRbacPathRepository Create()
        {
            DateTime utcNow = DateTime.UtcNow;
            List<SecurityEvidencePathHopRecord> hops =
            [
                new()
                {
                    HopRowId = Guid.NewGuid(),
                    PathId = PathId,
                    TenantId = TenantId,
                    HopOrdinal = 1,
                    FromNodeId = "start",
                    ToNodeId = "station",
                    EdgeType = "role-assignment",
                    ProvenanceKind = ProvenanceKind.ObservedFact,
                    HopConfidenceBand = PathConfidenceBand.Confirmed,
                    EvidenceReference = "arm:role-definition:Storage%20Blob%20Data%20Reader",
                },
                new()
                {
                    HopRowId = Guid.NewGuid(),
                    PathId = PathId,
                    TenantId = TenantId,
                    HopOrdinal = 2,
                    FromNodeId = "station",
                    ToNodeId = "resource:sa",
                    EdgeType = GraphEdgeTypes.CanRead,
                    ProvenanceKind = ProvenanceKind.ObservedFact,
                    HopConfidenceBand = PathConfidenceBand.Confirmed,
                    InferenceSource = GraphEdgeInferenceSources.InventoryRbacDataPlaneMap,
                    EvidenceReference = "arm:role-definition:Storage%20Blob%20Data%20Reader",
                },
            ];

            SecurityEvidencePathRecord header = new()
            {
                PathId = PathId,
                TenantId = TenantId,
                WorkspaceId = WorkspaceId,
                ProjectId = ProjectId,
                SnapshotId = SnapshotId,
                PathKind = PathKind.Privilege,
                PathConfidenceBand = PathConfidenceBand.Confirmed,
                CreatedUtc = utcNow,
                UpdatedUtc = utcNow,
            };

            SecurityEvidencePathGuard.ValidatedPath validated =
                SecurityEvidencePathGuard.ValidateAndMaterialize(header, hops);

            return new InventoryRbacPathRepository
            {
                StoredPath = validated.Path,
                StoredHops = validated.Hops.ToList(),
            };
        }

        public static InventoryRbacPathRepository CreateWithUnknownRoleActionsHop()
        {
            DateTime utcNow = DateTime.UtcNow;
            List<SecurityEvidencePathHopRecord> hops =
            [
                new()
                {
                    HopRowId = Guid.NewGuid(),
                    PathId = PathId,
                    TenantId = TenantId,
                    HopOrdinal = 1,
                    FromNodeId = "a",
                    ToNodeId = "b",
                    EdgeType = "role-assignment",
                    ProvenanceKind = ProvenanceKind.ObservedFact,
                    HopConfidenceBand = PathConfidenceBand.Confirmed,
                    EvidenceReference = "arm:role-definition:CustomRole",
                },
                new()
                {
                    HopRowId = Guid.NewGuid(),
                    PathId = PathId,
                    TenantId = TenantId,
                    HopOrdinal = 2,
                    FromNodeId = "b",
                    ToNodeId = "c",
                    EdgeType = "unknown-role-actions",
                    ProvenanceKind = ProvenanceKind.ObservedFact,
                    HopConfidenceBand = PathConfidenceBand.Confirmed,
                    InferenceSource = GraphEdgeInferenceSources.InventoryRbacAssignment,
                    EvidenceReference = "inventory:role:unmapped",
                },
            ];

            SecurityEvidencePathRecord header = new()
            {
                PathId = PathId,
                TenantId = TenantId,
                WorkspaceId = WorkspaceId,
                ProjectId = ProjectId,
                SnapshotId = SnapshotId,
                PathKind = PathKind.Privilege,
                PathConfidenceBand = PathConfidenceBand.Confirmed,
                CreatedUtc = utcNow,
                UpdatedUtc = utcNow,
            };

            SecurityEvidencePathGuard.ValidatedPath validated =
                SecurityEvidencePathGuard.ValidateAndMaterialize(header, hops);

            return new InventoryRbacPathRepository
            {
                StoredPath = validated.Path,
                StoredHops = validated.Hops.ToList(),
            };
        }

        public Task<SecurityEvidencePathRecord?> TryGetByIdAsync(
            Guid tenantId,
            Guid pathId,
            CancellationToken cancellationToken = default)
        {
            if (pathId != PathId || tenantId != TenantId)
            {
                return Task.FromResult<SecurityEvidencePathRecord?>(null);
            }

            return Task.FromResult<SecurityEvidencePathRecord?>(StoredPath);
        }

        public Task<SecurityEvidencePathRecord?> TryGetByCanonicalHashAsync(
            Guid tenantId,
            Guid snapshotId,
            byte[] canonicalHopHashSha256,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<SecurityEvidencePathRecord?>(null);

        public Task<IReadOnlyList<SecurityEvidencePathHopRecord>> ListHopsByPathAsync(
            Guid tenantId,
            Guid pathId,
            CancellationToken cancellationToken = default)
        {
            if (pathId != PathId || tenantId != TenantId)
            {
                return Task.FromResult<IReadOnlyList<SecurityEvidencePathHopRecord>>([]);
            }

            return Task.FromResult<IReadOnlyList<SecurityEvidencePathHopRecord>>(StoredHops);
        }

        public Task<SecurityEvidencePathInsertResult> InsertIfNotExistsAsync(
            SecurityEvidencePathRecord pathHeader,
            IReadOnlyList<SecurityEvidencePathHopRecord> hops,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<(IReadOnlyList<SecurityEvidencePathRecord> Items, int TotalCount)> ListPagedAsync(
            Guid tenantId,
            Guid workspaceId,
            Guid projectId,
            SecurityEvidencePathListFilter filter,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<SecurityEvidencePathRecord>> ListBySnapshotAsync(
            ProjectSnapshotScopeKey scope,
            CancellationToken cancellationToken = default)
        {
            if (StoredPath.SnapshotId != scope.SnapshotId
                || StoredPath.TenantId != scope.Project.TenantId
                || StoredPath.WorkspaceId != scope.Project.WorkspaceId
                || StoredPath.ProjectId != scope.Project.ProjectId)
            {
                return Task.FromResult<IReadOnlyList<SecurityEvidencePathRecord>>([]);
            }

            return Task.FromResult<IReadOnlyList<SecurityEvidencePathRecord>>([StoredPath]);
        }

        public Task<IReadOnlyList<SecurityEvidencePathWithHops>> ListSharedControlFanOutHopsBySnapshotAsync(
            ProjectSnapshotScopeKey scope,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class StubSearchCoverageRepository : ISecurityEvidencePathSearchCoverageRepository
    {
        private readonly IReadOnlyList<SecurityEvidencePathSearchCoverageRecord> rows;

        private StubSearchCoverageRepository(IReadOnlyList<SecurityEvidencePathSearchCoverageRecord> rows)
        {
            this.rows = rows;
        }

        public static StubSearchCoverageRepository Empty => new([]);

        public static StubSearchCoverageRepository WithMaxPathsCapReached(Guid snapshotId) =>
            new(
            [
                new SecurityEvidencePathSearchCoverageRecord
                {
                    SearchCoverageId = Guid.NewGuid(),
                    TenantId = TenantId,
                    WorkspaceId = WorkspaceId,
                    ProjectId = ProjectId,
                    SnapshotId = snapshotId,
                    EngineName = "privilege-path",
                    LimitKind = SecurityEvidencePathSearchLimitKind.MaxPaths,
                    LimitValue = 64,
                    PathsEmitted = 64,
                    CreatedUtc = DateTime.UtcNow,
                },
            ]);

        public Task ReplaceForEngineAsync(
            ScopeContext scope,
            Guid snapshotId,
            string engineName,
            IReadOnlyList<SecurityEvidencePathSearchCoverageRecord> rows,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<SecurityEvidencePathSearchCoverageRecord>> ListBySnapshotAsync(
            ScopeContext scope,
            Guid snapshotId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(snapshotId == SnapshotId ? rows : []);
    }
}