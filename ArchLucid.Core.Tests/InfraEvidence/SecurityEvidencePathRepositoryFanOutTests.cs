using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Core.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class SecurityEvidencePathRepositoryFanOutTests
{
    [Fact]
    public async Task Default_projection_keeps_matching_hops_and_omits_unrelated_paths()
    {
        ProjectSnapshotScopeKey scope = CreateScope();
        SecurityEvidencePathRecord matchingPath = new() { PathId = Guid.NewGuid() };
        SecurityEvidencePathRecord unrelatedPath = new() { PathId = Guid.NewGuid() };
        const string edgeType = SecureNowArchitectConstants.SharedControlFanOutHopEdgeType;
        var repository = new SnapshotRepository(
        [
            new(unrelatedPath, [Hop(1, "ordinary")]),
            new(matchingPath, [Hop(1, edgeType), Hop(2, "ordinary"), Hop(3, edgeType.ToUpperInvariant())]),
        ]);

        ISecurityEvidencePathRepository port = repository;
        using CancellationTokenSource cancellation = new();
        IReadOnlyList<SecurityEvidencePathWithHops> result =
            await port.ListSharedControlFanOutHopsBySnapshotAsync(scope, cancellation.Token);

        SecurityEvidencePathWithHops path = Assert.Single(result);
        Assert.Same(matchingPath, path.Path);
        Assert.Equal(new[] { 1, 3 }, path.Hops.Select(x => x.HopOrdinal));
        Assert.Same(scope, repository.LastScope);
        Assert.Equal(cancellation.Token, repository.LastCancellation);
    }

    [Fact]
    public async Task Default_projection_honors_cancellation_before_reading()
    {
        var repository = new SnapshotRepository([]);
        ISecurityEvidencePathRepository port = repository;
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            port.ListSharedControlFanOutHopsBySnapshotAsync(CreateScope(), new CancellationToken(canceled: true)));
        Assert.Null(repository.LastScope);
    }

    private static ProjectSnapshotScopeKey CreateScope() =>
        ProjectSnapshotScopeKey.Create(ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()), Guid.NewGuid());

    private static SecurityEvidencePathHopRecord Hop(int index, string edgeType) =>
        new() { HopOrdinal = index, EdgeType = edgeType };

    private sealed class SnapshotRepository(IReadOnlyList<SecurityEvidencePathWithHops> rows) : ISecurityEvidencePathRepository
    {
        public ProjectSnapshotScopeKey? LastScope { get; private set; }

        public CancellationToken LastCancellation { get; private set; }

        public Task<IReadOnlyList<SecurityEvidencePathWithHops>> ListWithHopsBySnapshotAsync(
            ProjectSnapshotScopeKey scope, CancellationToken cancellationToken)
        {
            LastScope = scope;
            LastCancellation = cancellationToken;
            return Task.FromResult(rows);
        }

        public Task<SecurityEvidencePathRecord?> TryGetByIdAsync(Guid tenantId, Guid pathId,
            CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<SecurityEvidencePathRecord?> TryGetByCanonicalHashAsync(Guid tenantId, Guid snapshotId,
            byte[] canonicalHopHashSha256, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<SecurityEvidencePathHopRecord>> ListHopsByPathAsync(Guid tenantId, Guid pathId,
            CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<SecurityEvidencePathInsertResult> InsertIfNotExistsAsync(SecurityEvidencePathRecord pathHeader,
            IReadOnlyList<SecurityEvidencePathHopRecord> hops, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<(IReadOnlyList<SecurityEvidencePathRecord> Items, int TotalCount)> ListPagedAsync(Guid tenantId,
            Guid workspaceId, Guid projectId, SecurityEvidencePathListFilter filter, int page, int pageSize,
            CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<SecurityEvidencePathRecord>> ListBySnapshotAsync(ProjectSnapshotScopeKey scope,
            CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
