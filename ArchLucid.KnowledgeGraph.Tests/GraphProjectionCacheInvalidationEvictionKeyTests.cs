using ArchLucid.Core.Scoping;
using ArchLucid.KnowledgeGraph.Caching;

using FluentAssertions;

namespace ArchLucid.KnowledgeGraph.Tests;

/// <summary>
///     FND-177 census for Redis graph projection invalidation: the subscriber only removes a
///     scope-keyed projection cache entry. It does not hydrate runs, manifests, or evidence.
/// </summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class GraphProjectionCacheInvalidationEvictionKeyTests
{
    [Fact]
    public void Projection_cache_key_embeds_exact_tenant_workspace_project_run_and_snapshot()
    {
        ScopeContext scope = new()
        {
            TenantId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"),
            WorkspaceId = Guid.Parse("11111111-2222-3333-4444-555555555555"),
            ProjectId = Guid.Parse("66666666-7777-8888-9999-aaaaaaaaaaaa"),
        };
        Guid runId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        Guid snapshotId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

        string key = GraphSnapshotProjectionCacheKeys.Projection(scope, runId, snapshotId);

        key.Should().Be(
            "al:kgproj:"
            + $"{scope.TenantId:N}:{scope.WorkspaceId:N}:{scope.ProjectId:N}:{runId:N}:{snapshotId:N}");
    }

    [Fact]
    public void Foreign_project_payload_resolves_a_distinct_eviction_key()
    {
        Guid tenantId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
        Guid workspaceId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");
        Guid ownerProject = Guid.Parse("12121212-1212-1212-1212-121212121212");
        Guid foreignProject = Guid.Parse("34343434-3434-3434-3434-343434343434");
        Guid runId = Guid.Parse("56565656-5656-5656-5656-565656565656");
        Guid snapshotId = Guid.Parse("78787878-7878-7878-7878-787878787878");

        string ownerKey = GraphSnapshotProjectionCacheKeys.Projection(
            new ScopeContext
            {
                TenantId = tenantId,
                WorkspaceId = workspaceId,
                ProjectId = ownerProject,
            },
            runId,
            snapshotId);
        string foreignKey = GraphSnapshotProjectionCacheKeys.Projection(
            new ScopeContext
            {
                TenantId = tenantId,
                WorkspaceId = workspaceId,
                ProjectId = foreignProject,
            },
            runId,
            snapshotId);

        foreignKey.Should().NotBe(ownerKey);
    }
}
