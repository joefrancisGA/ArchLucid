using ArchLucid.Application.InfraEvidence.OperationalImpact;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class OperationalDependencyConcentrationTests
{
    [Fact]
    public void Two_alternatives_survive_a_replica_loss_but_not_their_common_dependency()
    {
        var scope = Scope();
        var result = OperationalDependencyConcentration.Assess(scope, scope, Topology(true),
            [new(["replica-a"]), new(["shared-power"]), new(["replica-a", "replica-b"])])!;
        Assert.True(result.CompleteTopology);
        Assert.Equal(3, result.Cases.Count);
        Assert.Empty(result.Cases[0].DefiniteNewCriticalOutages);
        Assert.Empty(result.Cases[0].PossibleNewCriticalOutages);
        Assert.All(result.Cases.Skip(1), row =>
        {
            Assert.Equal(["checkout", "shipping"], row.DefiniteNewCriticalOutages);
            Assert.Equal(["checkout", "shipping"], row.PossibleNewCriticalOutages);
        });
    }

    [Fact]
    public void Incomplete_topology_preserves_uncertainty_and_foreign_snapshot_is_not_compared()
    {
        var scope = Scope();
        var graph = Topology(false);
        Assert.Null(OperationalDependencyConcentration.Assess(scope, Scope(), graph, [new(["shared-power"])]));
        Assert.Null(OperationalDependencyConcentration.Assess(scope, scope, graph, [new(["foreign-node"])]));
        Assert.Null(OperationalDependencyConcentration.Assess(scope, scope, graph,
            [new(["replica-a", "replica-b"]), new(["replica-b", "replica-a"])]));
        var result = OperationalDependencyConcentration.Assess(scope, scope, graph, [new(["shared-power"])])!;
        Assert.False(result.CompleteTopology);
        var row = Assert.Single(result.Cases);
        Assert.Empty(row.DefiniteNewCriticalOutages);
        Assert.Equal(["checkout", "shipping"], row.PossibleNewCriticalOutages);
    }

    private static OperationalScenario Topology(bool complete) => new([
        new("shared-power", OperationalAvailability.Available, false, []),
        new("replica-a", OperationalAvailability.Available, false, [["shared-power"]]),
        new("replica-b", OperationalAvailability.Available, false, [["shared-power"]]),
        new("checkout", OperationalAvailability.Available, true, [["replica-a", "replica-b"]]),
        new("shipping", OperationalAvailability.Available, true, [["replica-b", "replica-a"]]),
        new("already-down", OperationalAvailability.Unavailable, true, []),
    ], [], complete);

    private static ProjectSnapshotScopeKey Scope() => ProjectSnapshotScopeKey.Create(
        ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()), Guid.NewGuid());
}
