using ArchLucid.Application.Analysis.HistoricalImpact;
using ArchLucid.Core.Persistence.ApplicationPorts.HistoricalImpact;
using ArchLucid.Core.Scoping;

using Moq;

using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalImpactProjection;
using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalLineage;

namespace ArchLucid.Application.Tests.Analysis.HistoricalImpact;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class HistoricalImpactQueryTests
{
    [Fact]
    public async Task Reports_distinct_shared_dependents_and_unindexed_history_without_leaving_active_scope()
    {
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        ProjectScopeKey key = ProjectScopeKey.From(scope);
        Guid first = Guid.NewGuid();
        Guid second = Guid.NewGuid();
        Guid unknown = Guid.NewGuid();
        string sha = new('A', 64);
        var defect = new Defect(ComponentKind.Component, "shared", ["1"], [sha]);
        Mock<IHistoricalImpactStore> store = new(MockBehavior.Strict);
        store.Setup(repo => repo.ReadAsync(key, Product.Authority, defect, null, 3, CancellationToken.None))
            .ReturnsAsync(new Page([Build(first, "1"), Build(second, "2"), new(unknown, null)], unknown));
        var sut = new HistoricalImpactQuery(store.Object, Mock.Of<IScopeContextProvider>(provider => provider.GetCurrentScope() == scope));

        var page = await sut.InvestigateAsync(key, Product.Authority, defect, take: 3);

        Assert.Equal(unknown, page.NextAfterSourceId);
        Assert.All(page.Sources[0].Records, row => Assert.Equal(ImpactState.ConfirmedExposure, row.State));
        Assert.All(page.Sources[1].Records, row => Assert.Equal(ImpactState.DemonstrablyUnaffected, row.State));
        Assert.False(page.Sources[2].HasVerifiedProjection);
        Assert.Equal(ImpactState.UnknownLineage, Assert.Single(page.Sources[2].Records).State);
        foreach (ProjectScopeKey foreign in new[]
        {
            ProjectScopeKey.Create(Guid.NewGuid(), key.WorkspaceId, key.ProjectId),
            ProjectScopeKey.Create(key.TenantId, Guid.NewGuid(), key.ProjectId),
            ProjectScopeKey.Create(key.TenantId, key.WorkspaceId, Guid.NewGuid())
        })
            await Assert.ThrowsAsync<InvalidOperationException>(() => sut.InvestigateAsync(foreign, Product.Authority, defect));

        store.VerifyAll();
        store.VerifyNoOtherCalls();

        RetainedSource Build(Guid id, string version) => new(id, new Source(id, Product.Authority, sha,
        [
            new("stage", RecordKind.StageOutput, true, [new(ComponentKind.Component, "shared", version, sha, true)], []),
            new("finding", RecordKind.Finding, true, [], [new("stage", true)]),
            new("assessment", RecordKind.Assessment, true, [], [new("finding", true)])
        ]));
    }
}
