using ArchLucid.Application.InfraEvidence.OperationalImpact;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;

using FluentAssertions;


namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class OperationalDependencyConcentrationGraphScenarioBuilderTests
{
    [Fact]
    public void TryBuild_projects_shared_dns_loss_as_definite_critical_outage()
    {
        OperationalDependencyScope scope = new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        OperationalDependencySnapshot stamp = new(OperationalDependencySource.AzureInventory, Guid.NewGuid(), "v1", DateTime.UtcNow);
        ArchLucid.Application.OperationalDependencies.OperationalDependencyNode[] nodes =
        [
            new("service", "Service", OperationalDependencyNodeKind.BusinessService, OperationalDependencyCriticality.Critical),
            new("shared-dns", "DNS", OperationalDependencyNodeKind.Dns, OperationalDependencyCriticality.Standard),
        ];

        OperationalDependencyEdge edge = new(
            "service",
            "shared-dns",
            OperationalDependencyKind.DnsConfiguration,
            new(OperationalDependencyRequirement.Required),
            new(stamp, "edge-1", "requires-dns", ProvenanceKind.ObservedFact, null));

        OperationalDependencyGraph graph = new(scope, stamp, nodes, [edge]);
        ProjectScopeKey projectScope = ProjectScopeKey.Create(scope.TenantId, scope.WorkspaceId, scope.ProjectId);

        OperationalDependencyConcentrationGraphScenarioBuilder.BuildResult? built =
            OperationalDependencyConcentrationGraphScenarioBuilder.TryBuild(graph);

        built.Should().NotBeNull();
        built!.Request.Should().NotBeNull();
        built.Request!.Contingencies.Should().ContainSingle();

        OperationalDependencyConcentrationPreviewResponse? preview =
            OperationalDependencyConcentrationAdvisoryService.TryPreview(projectScope, stamp.SnapshotId, built.Request);

        preview.Should().NotBeNull();
        preview!.Cases.Should().ContainSingle();
        preview.Cases[0].DefiniteNewCriticalOutages.Should().Contain("service");
    }

    [Fact]
    public void TryBuild_honors_explicit_additional_contingencies_without_auto_fan_in()
    {
        OperationalDependencyScope scope = new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        OperationalDependencySnapshot stamp = new(OperationalDependencySource.AzureInventory, Guid.NewGuid(), "v1", DateTime.UtcNow);
        ArchLucid.Application.OperationalDependencies.OperationalDependencyNode[] nodes =
        [
            new("service", "Service", OperationalDependencyNodeKind.BusinessService, OperationalDependencyCriticality.Critical),
            new("shared-dns", "DNS", OperationalDependencyNodeKind.Dns, OperationalDependencyCriticality.Standard),
        ];

        OperationalDependencyEdge edge = new(
            "service",
            "shared-dns",
            OperationalDependencyKind.DnsConfiguration,
            new(OperationalDependencyRequirement.Required),
            new(stamp, "edge-1", "requires-dns", ProvenanceKind.ObservedFact, null));

        OperationalDependencyGraph graph = new(scope, stamp, nodes, [edge]);

        OperationalDependencyConcentrationGraphScenarioBuilder.BuildResult? built =
            OperationalDependencyConcentrationGraphScenarioBuilder.TryBuild(
                graph,
                maxContingencies: 0,
                additionalContingencies: [["shared-dns"]]);

        built.Should().NotBeNull();
        built!.Request.Should().NotBeNull();
        built.Request!.Contingencies.Should().ContainSingle();
    }

    [Fact]
    public void TryBuild_can_include_auto_n2_pair_contingencies()
    {
        OperationalDependencyScope scope = new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        OperationalDependencySnapshot stamp = new(OperationalDependencySource.AzureInventory, Guid.NewGuid(), "v1", DateTime.UtcNow);
        ArchLucid.Application.OperationalDependencies.OperationalDependencyNode[] nodes =
        [
            new("service", "Service", OperationalDependencyNodeKind.BusinessService, OperationalDependencyCriticality.Critical),
            new("dns-a", "DNS A", OperationalDependencyNodeKind.Dns, OperationalDependencyCriticality.Standard),
            new("dns-b", "DNS B", OperationalDependencyNodeKind.Dns, OperationalDependencyCriticality.Standard),
        ];

        OperationalDependencyEdge Edge(string dependency) => new(
            "service",
            dependency,
            OperationalDependencyKind.DnsConfiguration,
            new(OperationalDependencyRequirement.Required),
            new(stamp, $"edge-{dependency}", "requires-dns", ProvenanceKind.ObservedFact, null));

        OperationalDependencyGraph graph = new(scope, stamp, nodes, [Edge("dns-a"), Edge("dns-b")]);

        OperationalDependencyConcentrationGraphScenarioBuilder.BuildResult? built =
            OperationalDependencyConcentrationGraphScenarioBuilder.TryBuild(
                graph,
                maxContingencies: 8,
                includeAutoN2Contingencies: true);

        built.Should().NotBeNull();
        built!.Request.Should().NotBeNull();
        built.Request!.Contingencies.Should().Contain(row => row.UnavailableDependencyIds.Count == 2);
    }

    [Fact]
    public void TryPreviewFromRecordedGraph_surfaces_partial_collection_gap()
    {
        OperationalDependencyScope scope = new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        OperationalDependencySnapshot stamp = new(OperationalDependencySource.AzureInventory, Guid.NewGuid(), "v1", DateTime.UtcNow);
        OperationalDependencyGraph graph = new(
            scope,
            stamp,
            [new ArchLucid.Application.OperationalDependencies.OperationalDependencyNode("service", "Service", OperationalDependencyNodeKind.BusinessService, OperationalDependencyCriticality.Critical)],
            [],
            discovery: new OperationalDependencyDiscovery(PartialCollection: true, PermissionGap: false, UnsupportedResources: false));

        ProjectScopeKey projectScope = ProjectScopeKey.Create(scope.TenantId, scope.WorkspaceId, scope.ProjectId);

        OperationalDependencyConcentrationGraphPreviewResponse? response =
            OperationalDependencyConcentrationAdvisoryService.TryPreviewFromRecordedGraph(
                projectScope,
                stamp.SnapshotId,
                graph);

        response.Should().NotBeNull();
        response!.CompletenessGaps.Should().Contain("partial_collection");
        response.CompletenessGaps.Should().Contain("no_critical_dependency_edges");
        response.Preview.Should().BeNull();
    }
}