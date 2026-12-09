using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.OperationalDependencies;

[Trait("Category", "Unit")]
public sealed class FailureDomainIndependenceAdvisoryServiceTests
{
    [Fact]
    public void TryEvaluateRecordedGraph_reports_shared_dns_dependency()
    {
        OperationalDependencyScope scope = new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        OperationalDependencySnapshot stamp = new(OperationalDependencySource.AzureInventory, Guid.NewGuid(), "inventory-1", DateTime.UtcNow);
        OperationalDependencyNode[] nodes =
        [
            new("primary", "Primary", OperationalDependencyNodeKind.Application, OperationalDependencyCriticality.Critical),
            new("standby", "Standby", OperationalDependencyNodeKind.Application, OperationalDependencyCriticality.Standard),
            new("resolver", "Resolver", OperationalDependencyNodeKind.Dns, OperationalDependencyCriticality.Standard),
        ];

        OperationalDependencyEdge Edge(string dependent) => new(
            dependent,
            "resolver",
            OperationalDependencyKind.DnsConfiguration,
            new(OperationalDependencyRequirement.Required),
            new(stamp, $"dns-{dependent}", "requires-resolver", ProvenanceKind.ObservedFact, null));

        OperationalDependencyGraph graph = new(
            scope,
            stamp,
            nodes,
            [Edge("primary"), Edge("standby")]);

        FailureDomainIndependenceAdvisoryResponse? response =
            FailureDomainIndependenceAdvisoryService.TryEvaluateRecordedGraph(graph, "primary", "standby");

        response.Should().NotBeNull();
        response!.Verdict.Should().Be("shared");
        response.SharedDependencies.Should().Contain(row => row.Kind == "dns" && row.DependencyId == "resolver");
        response.SharedDependencies.Should().OnlyContain(row => row.ProvenanceBasis == "confirmed");
        response.AuthorizesExecution.Should().BeFalse();
    }

    [Fact]
    public void TryEvaluateRecordedGraphBatch_returns_per_pair_advisories()
    {
        OperationalDependencyScope scope = new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        OperationalDependencySnapshot stamp = new(OperationalDependencySource.AzureInventory, Guid.NewGuid(), "inventory-1", DateTime.UtcNow);
        OperationalDependencyNode[] nodes =
        [
            new("primary", "Primary", OperationalDependencyNodeKind.Application, OperationalDependencyCriticality.Critical),
            new("standby", "Standby", OperationalDependencyNodeKind.Application, OperationalDependencyCriticality.Standard),
            new("resolver", "Resolver", OperationalDependencyNodeKind.Dns, OperationalDependencyCriticality.Standard),
        ];

        OperationalDependencyEdge Edge(string dependent) => new(
            dependent,
            "resolver",
            OperationalDependencyKind.DnsConfiguration,
            new(OperationalDependencyRequirement.Required),
            new(stamp, $"dns-{dependent}", "requires-resolver", ProvenanceKind.ObservedFact, null));

        OperationalDependencyGraph graph = new(
            scope,
            stamp,
            nodes,
            [Edge("primary"), Edge("standby")]);

        List<FailureDomainNodePair> pairs =
        [
            new() { PrimaryNodeId = "primary", StandbyNodeId = "standby" },
            new() { PrimaryNodeId = "", StandbyNodeId = "standby" },
        ];

        FailureDomainIndependenceBatchResponse? batch =
            FailureDomainIndependenceAdvisoryService.TryEvaluateRecordedGraphBatch(graph, pairs);

        batch.Should().NotBeNull();
        batch!.Results.Should().HaveCount(2);
        batch.Results[0].Advisory!.Verdict.Should().Be("shared");
        batch.Results[1].BindingGap.Should().Be("failure_domain_pair_invalid");
    }
}