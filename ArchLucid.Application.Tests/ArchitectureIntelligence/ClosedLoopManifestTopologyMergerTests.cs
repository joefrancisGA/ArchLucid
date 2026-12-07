using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Manifest;
using ArchLucid.Core.Costing;
using ArchLucid.Core.Manifest;

using FluentAssertions;

namespace ArchLucid.Application.Tests.ArchitectureIntelligence;

[Trait("Category", "Unit")]
public sealed class ClosedLoopManifestTopologyMergerTests
{
    [Theory]
    [InlineData("Azure App Service", RuntimePlatform.AppService)]
    [InlineData("Azure Container Apps", RuntimePlatform.ContainerApps)]
    public void Golden_platform_requirements_do_not_become_manifest_topology_without_an_explicit_design(
        string proposedAppPlatform,
        RuntimePlatform expectedAppPlatform)
    {
        var request = ArchLucid.Core.GoldenCorpus.GoldenCohortArchitectureRequestFactory.FromCohortItem(
            new() { Id = "gc-001", Title = "Baseline Azure web workload (single region)" });
        var extractor = new DifficultyBasedExtractionRouter();
        var declared = extractor.Extract(
            string.Join(Environment.NewLine, request.RequiredCapabilities.Select(capability => $"Requirement: {capability}")),
            "synthetic-golden-requirements");
        var current = extractor.Extract(
            "Current state:\nService: Azure App Service\nComponent: Azure SQL",
            "synthetic-current-state");
        Assert.Equal(2, declared.Count);
        Assert.Equal(2, current.Count);
        Assert.All(declared, row => Assert.Equal(ArchitectureElementKind.FunctionalRequirement, row.Kind));
        Assert.All(current, row => Assert.Equal(ArchitectureLifecycleScope.CurrentState, row.LifecycleScope));

        var manifest = new ManifestDocument();
        var model = new ArchitectureKnowledgeModel
        {
            ModelId = "synthetic-golden",
            TenantId = "synthetic-tenant",
            Elements = [.. declared, .. current],
        };
        ClosedLoopManifestTopologyMerger.MergePublishableTopology(manifest, model);
        Assert.Empty(manifest.Topology.Services);
        Assert.Empty(manifest.Topology.Datastores);

        var target = extractor.Extract(
            $"Target state:\nService: {proposedAppPlatform}\nComponent: Azure SQL",
            "synthetic-target-state");
        Assert.Equal(2, target.Count);
        Assert.All(target, row => Assert.Equal(ArchitectureLifecycleScope.TargetState, row.LifecycleScope));
        ClosedLoopManifestTopologyMerger.MergePublishableTopology(
            manifest,
            new ArchitectureKnowledgeModel
            {
                ModelId = model.ModelId,
                TenantId = model.TenantId,
                Elements = [.. model.Elements, .. target],
            });
        Assert.Equal(expectedAppPlatform, Assert.Single(manifest.Topology.Services).RuntimePlatform);
        Assert.Equal(RuntimePlatform.SqlServer, Assert.Single(manifest.Topology.Datastores).RuntimePlatform);
    }

    [Theory]
    [InlineData("Google Cloud SQL for PostgreSQL", RuntimePlatform.CloudSql, CloudProvider.Gcp)]
    [InlineData("Amazon RDS", RuntimePlatform.Rds, CloudProvider.Aws)]
    [InlineData("AWS RDS for PostgreSQL", RuntimePlatform.Rds, CloudProvider.Aws)]
    [InlineData("Azure SQL Managed Instance", RuntimePlatform.SqlServer, CloudProvider.Azure)]
    [InlineData("Orders SQL Database", RuntimePlatform.SqlServer, CloudProvider.Azure)]
    public void MergePublishableTopology_preserves_managed_datastore_provider(
        string name,
        RuntimePlatform expectedPlatform,
        CloudProvider expectedCloud)
    {
        ManifestDocument manifest = new();
        ArchitectureKnowledgeModel model = new()
        {
            ModelId = "model-1",
            TenantId = "tenant-1",
            Elements =
            [
                new ArchitectureModelElement
                {
                    ElementId = "managed-database",
                    Kind = ArchitectureElementKind.Component,
                    Name = name,
                    LifecycleScope = ArchitectureLifecycleScope.TargetState,
                },
            ],
        };

        ClosedLoopManifestTopologyMerger.MergePublishableTopology(manifest, model);

        Assert.Empty(manifest.Topology.Services);
        var datastore = Assert.Single(manifest.Topology.Datastores);
        Assert.Equal(DatastoreType.Sql, datastore.DatastoreType);
        Assert.Equal(expectedPlatform, datastore.RuntimePlatform);
        Assert.Equal(expectedCloud, RuntimePlatformCloudFamily.ResolveCloudFamily(datastore.RuntimePlatform));
    }

    [Fact]
    public void MergePublishableTopology_adds_services_datastores_and_relationships()
    {
        ManifestDocument manifest = new();
        ArchitectureKnowledgeModel model = new()
        {
            ModelId = "model-1",
            TenantId = "tenant-1",
            Elements =
            [
                new ArchitectureModelElement
                {
                    ElementId = "svc-api",
                    Kind = ArchitectureElementKind.Component,
                    Name = "Order API",
                    Description = "Public HTTPS API",
                    LifecycleScope = ArchitectureLifecycleScope.TargetState,
                },
                new ArchitectureModelElement
                {
                    ElementId = "ds-sql",
                    Kind = ArchitectureElementKind.Component,
                    Name = "Orders SQL Database",
                    Description = "Primary relational datastore",
                    LifecycleScope = ArchitectureLifecycleScope.TargetState,
                },
                new ArchitectureModelElement
                {
                    ElementId = "flow-write",
                    Kind = ArchitectureElementKind.DataFlow,
                    Name = "API writes orders",
                    Description = "Persist order payloads",
                    RelatedElementIds = ["svc-api", "ds-sql"],
                },
            ],
        };

        ClosedLoopManifestTopologyMergeResult result =
            ClosedLoopManifestTopologyMerger.MergePublishableTopology(manifest, model);

        result.MergedServiceCount.Should().Be(1);
        result.MergedDatastoreCount.Should().Be(1);
        result.MergedRelationshipCount.Should().Be(1);
        manifest.Topology.Services.Should().ContainSingle(service => service.ServiceName == "Order API");
        manifest.Topology.Datastores.Should().ContainSingle(datastore => datastore.DatastoreName == "Orders SQL Database");
        manifest.Topology.Relationships.Should().ContainSingle(relationship =>
            relationship.RelationshipType == RelationshipType.WritesTo);
        manifest.Topology.Resources.Should().Contain("ClosedLoopStrengthened");
    }

    [Fact]
    public void MergePublishableTopology_keeps_node_ids_distinct_when_element_ids_only_differ_by_hyphens()
    {
        ManifestDocument manifest = new();
        ArchitectureKnowledgeModel model = new()
        {
            ModelId = "model-1",
            TenantId = "tenant-1",
            Elements =
            [
                new ArchitectureModelElement
                {
                    ElementId = "svc-api",
                    Kind = ArchitectureElementKind.Component,
                    Name = "Public API",
                    LifecycleScope = ArchitectureLifecycleScope.TargetState,
                },
                new ArchitectureModelElement
                {
                    ElementId = "svcapi",
                    Kind = ArchitectureElementKind.Component,
                    Name = "Internal API",
                    LifecycleScope = ArchitectureLifecycleScope.TargetState,
                },
                new ArchitectureModelElement
                {
                    ElementId = "flow-read",
                    Kind = ArchitectureElementKind.DataFlow,
                    Name = "Public API reads from internal API",
                    RelatedElementIds = ["svc-api", "svcapi"],
                },
            ],
        };

        ClosedLoopManifestTopologyMergeResult result =
            ClosedLoopManifestTopologyMerger.MergePublishableTopology(manifest, model);

        result.MergedServiceCount.Should().Be(2);
        result.MergedRelationshipCount.Should().Be(1);
        manifest.Topology.Services.Select(static service => service.ServiceId).Should().OnlyHaveUniqueItems();

        ManifestRelationship relationship = manifest.Topology.Relationships.Should().ContainSingle().Subject;
        relationship.SourceId.Should().NotBe(relationship.TargetId);
    }

    [Fact]
    public void MergePublishableTopology_skips_dataflow_when_relationship_type_cannot_be_stored()
    {
        ManifestDocument manifest = new();
        ArchitectureKnowledgeModel model = new()
        {
            ModelId = "model-1",
            TenantId = "tenant-1",
            Elements =
            [
                new ArchitectureModelElement
                {
                    ElementId = "svc-api",
                    Kind = ArchitectureElementKind.Component,
                    Name = "Order API",
                    LifecycleScope = ArchitectureLifecycleScope.TargetState,
                },
                new ArchitectureModelElement
                {
                    ElementId = "ds-sql",
                    Kind = ArchitectureElementKind.Component,
                    Name = "Orders SQL Database",
                    LifecycleScope = ArchitectureLifecycleScope.TargetState,
                },
                new ArchitectureModelElement
                {
                    ElementId = "flow-link",
                    Kind = ArchitectureElementKind.DataFlow,
                    Name = "Link",
                    Description = "No verb hint for relationship type",
                    RelatedElementIds = ["svc-api", "ds-sql"],
                },
            ],
        };

        ClosedLoopManifestTopologyMergeResult result =
            ClosedLoopManifestTopologyMerger.MergePublishableTopology(manifest, model);

        result.MergedRelationshipCount.Should().Be(0);
        manifest.Topology.Relationships.Should().BeEmpty();
    }

    [Theory]
    [InlineData("Worker subscribes to order events", RelationshipType.SubscribesTo)]
    [InlineData("Worker publishes order events", RelationshipType.PublishesTo)]
    [InlineData("Order events", RelationshipType.PublishesTo)]
    public void MergePublishableTopology_prefers_the_explicit_event_flow_verb(
        string flowName,
        RelationshipType expectedRelationshipType)
    {
        ManifestDocument manifest = new();
        ArchitectureKnowledgeModel model = new()
        {
            ModelId = "model-1",
            TenantId = "tenant-1",
            Elements =
            [
                new ArchitectureModelElement
                {
                    ElementId = "worker",
                    Kind = ArchitectureElementKind.Component,
                    Name = "Order Worker",
                    LifecycleScope = ArchitectureLifecycleScope.TargetState,
                },
                new ArchitectureModelElement
                {
                    ElementId = "broker",
                    Kind = ArchitectureElementKind.Component,
                    Name = "Order Event Broker",
                    LifecycleScope = ArchitectureLifecycleScope.TargetState,
                },
                new ArchitectureModelElement
                {
                    ElementId = "flow-event",
                    Kind = ArchitectureElementKind.DataFlow,
                    Name = flowName,
                    RelatedElementIds = ["worker", "broker"],
                },
            ],
        };

        ClosedLoopManifestTopologyMerger.MergePublishableTopology(manifest, model);

        manifest.Topology.Relationships.Should().ContainSingle()
            .Which.RelationshipType.Should().Be(expectedRelationshipType);
    }

    [Fact]
    public void MergePublishableTopology_skips_current_state_components()
    {
        ManifestDocument manifest = new();
        ArchitectureKnowledgeModel model = new()
        {
            ModelId = "model-1",
            TenantId = "tenant-1",
            Elements =
            [
                new ArchitectureModelElement
                {
                    ElementId = "legacy",
                    Kind = ArchitectureElementKind.Component,
                    Name = "Legacy Monolith",
                    LifecycleScope = ArchitectureLifecycleScope.CurrentState,
                },
            ],
        };

        ClosedLoopManifestTopologyMergeResult result =
            ClosedLoopManifestTopologyMerger.MergePublishableTopology(manifest, model);

        result.MergedServiceCount.Should().Be(0);
        manifest.Topology.Services.Should().BeEmpty();
    }
}
