using ArchLucid.Contracts.Governance.PolicyPacks;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Governance;

namespace ArchLucid.Persistence.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class PolicyPackRepositoryGetByIdsScopeTests
{
    [Fact]
    public async Task InMemory_GetByIdsAsync_excludes_pack_outside_ambient_scope()
    {
        Guid tenantId = Guid.Parse("d1d1d1d1-d1d1-d1d1-d1d1-d1d1d1d1d1d1");
        Guid workspaceId = Guid.Parse("d2d2d2d2-d2d2-d2d2-d2d2-d2d2d2d2d2d2");
        Guid projectId = Guid.Parse("d3d3d3d3-d3d3-d3d3-d3d3-d3d3d3d3d3d3");
        Guid foreignProjectId = Guid.Parse("d4d4d4d4-d4d4-d4d4-d4d4-d4d4d4d4d4d4");

        PolicyPack inScope = NewPack(tenantId, workspaceId, projectId, "in-scope");
        PolicyPack foreign = NewPack(tenantId, workspaceId, foreignProjectId, "foreign");

        InMemoryPolicyPackRepository repo = new(new FixedTestScopeContextProvider(
            new ScopeContext { TenantId = tenantId, WorkspaceId = workspaceId, ProjectId = projectId }));

        await repo.CreateAsync(inScope, CancellationToken.None);
        await repo.CreateAsync(foreign, CancellationToken.None);

        IReadOnlyList<PolicyPack> loaded = await repo.GetByIdsAsync(
            [inScope.PolicyPackId, foreign.PolicyPackId],
            CancellationToken.None);

        loaded.Should().ContainSingle(p => p.PolicyPackId == inScope.PolicyPackId);
        loaded.Should().NotContain(p => p.PolicyPackId == foreign.PolicyPackId);
    }

    private static PolicyPack NewPack(Guid tenantId, Guid workspaceId, Guid projectId, string name) =>
        new()
        {
            PolicyPackId = Guid.NewGuid(),
            TenantId = tenantId,
            WorkspaceId = workspaceId,
            ProjectId = projectId,
            Name = name,
            Description = "desc",
            PackType = PolicyPackType.BuiltIn,
            DistributionScope = PolicyPackDistributionScope.Platform,
            Status = PolicyPackStatus.Draft,
            CreatedUtc = TimeProvider.System.UtcNowDateTime(),
            CurrentVersion = "1.0.0"
        };
}