using ArchLucid.Application.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.Tests.InfraEvidence;

public sealed class SecureNowPostureCaptureTests
{
    private static readonly ProjectSnapshotScopeKey Key =
        ProjectSnapshotScopeKey.Create(ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()), Guid.NewGuid());
    private const string Asset = "/subscriptions/test/resourcegroups/demo/providers/Microsoft.Storage/storageAccounts/demo";
    private static readonly Guid AssetId = Guid.NewGuid();

    [Fact]
    public void Two_verified_paths_to_one_exact_asset_preserve_both_citations_without_double_counting()
    {
        var first = Path(Key.Project);
        var second = Path(Key.Project);
        var projected = SecureNowPostureCapture.ProjectPaths(Key, [second, first], [Resource(Asset)]);
        Assert.True(projected.Complete);
        var frozen = PostureLedger.Freeze(new(Key.SnapshotId, Guid.NewGuid(), DateTime.UnixEpoch,
            new string('A', 64), new string('B', 64), true, projected.Exposures));
        var exposure = Assert.Single(frozen.Exposures);
        Assert.Equal(AssetId, exposure.AssetId);
        Assert.Equal(new[] { first.Path.PathId, second.Path.PathId }.Order(), exposure.PathIds);
    }

    [Fact]
    public void Neither_ambiguous_inventory_nor_unsubstantiated_or_foreign_path_becomes_zero_exposure()
    {
        ProjectScopeKey foreign = ProjectScopeKey.Create(Key.TenantId, Key.WorkspaceId, Guid.NewGuid());
        foreach (var result in new[]
        {
            SecureNowPostureCapture.ProjectPaths(Key, [Path(Key.Project)], [Resource(Asset), Resource(Asset.ToLowerInvariant())]),
            SecureNowPostureCapture.ProjectPaths(Key, [Path(Key.Project, PathConfidenceBand.InsufficientEvidence)], [Resource(Asset)]),
            SecureNowPostureCapture.ProjectPaths(Key, [Path(foreign)], [Resource(Asset)]),
            SecureNowPostureCapture.ProjectPaths(Key, [Path(Key.Project)], []),
        })
        {
            Assert.False(result.Complete);
            Assert.Empty(result.Exposures);
        }
    }

    private static AzureInventoryResourceRecord Resource(string arm) => new()
    {
        TenantId = Key.TenantId, SnapshotId = Key.SnapshotId, CloudResourceId = AssetId, AzureResourceId = arm,
    };

    private static SecurityEvidencePathWithHops Path(ProjectScopeKey project,
        PathConfidenceBand band = PathConfidenceBand.HighlyLikely)
    {
        Guid path = Guid.NewGuid();
        return new(new()
        {
            TenantId = project.TenantId, WorkspaceId = project.WorkspaceId, ProjectId = project.ProjectId,
            SnapshotId = Key.SnapshotId, PathId = path, PathKind = PathKind.IntendedReachability,
            PathConfidenceBand = band,
        }, [new() { PathId = path, TenantId = project.TenantId, HopOrdinal = 1, ToNodeId = Asset, HopConfidenceBand = band }]);
    }
}
