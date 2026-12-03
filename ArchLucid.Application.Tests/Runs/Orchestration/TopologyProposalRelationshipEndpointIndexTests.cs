using ArchLucid.Application.Runs.Orchestration;
using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Manifest;
using ArchLucid.KnowledgeGraph;
using ArchLucid.KnowledgeGraph.Models;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Runs.Orchestration;

[Trait("Category", "Unit")]
public sealed class TopologyProposalRelationshipEndpointIndexTests
{
    [Fact]
    public void EndpointKeyIsKnown_accepts_synthetic_endpoint_with_internal_whitespace_after_prefix()
    {
        HashSet<string> knownEndpointKeys = new(StringComparer.OrdinalIgnoreCase)
        {
            "svc-api",
            "ds-sql",
        };

        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown("svc-  api", knownEndpointKeys)
            .Should()
            .BeTrue();
        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown("ds-  sql", knownEndpointKeys)
            .Should()
            .BeTrue();
    }

    [Fact]
    public void FilterKnownRelationships_keeps_relationship_when_synthetic_endpoints_have_internal_whitespace_after_prefix()
    {
        List<ManifestService> services =
        [
            new ManifestService { ServiceName = "api", ServiceId = "svc-api" },
        ];

        List<ManifestDatastore> datastores =
        [
            new ManifestDatastore { DatastoreName = "sql", DatastoreId = "ds-sql" },
        ];

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = "svc-  api",
                TargetId = "ds-  sql",
                RelationshipType = RelationshipType.ReadsFrom,
            },
        ];

        List<ManifestRelationship> filtered = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            services,
            datastores,
            relationships);

        filtered.Should().ContainSingle(relationship =>
            relationship.SourceId == "svc-  api" && relationship.TargetId == "ds-  sql");
    }

    [Fact]
    public void AddGraphNodeEndpointKeys_omits_ProposedChanges_source_id_from_known_endpoint_keys()
    {
        HashSet<string> knownEndpointKeys = new(StringComparer.OrdinalIgnoreCase);

        GraphNode node = new()
        {
            NodeId = "svc-worker",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "worker",
            Category = GraphTopologyCategories.Compute,
            SourceId = "ProposedChanges",
            SourceType = nameof(AgentType.Topology),
            Properties = new()
        };

        TopologyProposalRelationshipEndpointIndex.AddGraphNodeEndpointKeys(knownEndpointKeys, node);

        knownEndpointKeys.Should().NotContain("ProposedChanges");
        knownEndpointKeys.Should().Contain("worker");
        knownEndpointKeys.Should().Contain("svc-worker");
    }

    [Fact]
    public void AddGraphNodeResolutionKeys_omits_ProposedChanges_source_id_from_resolution_aliases()
    {
        Dictionary<string, string> endpointKeyToNodeId = new(StringComparer.OrdinalIgnoreCase);

        GraphNode node = new()
        {
            NodeId = "svc-worker",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "worker",
            Category = GraphTopologyCategories.Compute,
            SourceId = "ProposedChanges",
            SourceType = nameof(AgentType.Topology),
            Properties = new()
        };

        TopologyProposalRelationshipEndpointIndex.AddGraphNodeResolutionKeys(endpointKeyToNodeId, node);

        endpointKeyToNodeId.Should().NotContainKey("ProposedChanges");
        endpointKeyToNodeId["worker"].Should().Be("svc-worker");
        endpointKeyToNodeId["svc-worker"].Should().Be("svc-worker");
    }

    [Fact]
    public void EndpointKeyIsKnown_returns_false_for_null_or_whitespace_endpoint()
    {
        HashSet<string> knownEndpointKeys = new(StringComparer.OrdinalIgnoreCase) { "svc-api" };

        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown(null, knownEndpointKeys).Should().BeFalse();
        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown("   ", knownEndpointKeys).Should().BeFalse();
    }

    [Fact]
    public void FilterKnownRelationships_drops_relationship_when_either_endpoint_is_unknown()
    {
        List<ManifestService> services =
        [
            new ManifestService { ServiceName = "api", ServiceId = "svc-api" },
        ];

        List<ManifestDatastore> datastores =
        [
            new ManifestDatastore { DatastoreName = "sql", DatastoreId = "ds-sql" },
        ];

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = "svc-api",
                TargetId = "ds-missing",
                RelationshipType = RelationshipType.ReadsFrom,
            },
        ];

        List<ManifestRelationship> filtered = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            services,
            datastores,
            relationships);

        filtered.Should().BeEmpty();
    }

    [Fact]
    public void FilterKnownRelationships_keeps_relationship_when_source_endpoint_has_no_break_space_instead_of_ascii_space()
    {
        const string sourceWithNbsp = "api\u00A0gateway";

        List<ManifestService> services =
        [
            new ManifestService { ServiceName = "api gateway", ServiceId = "svc-api-gateway" },
        ];

        List<ManifestDatastore> datastores =
        [
            new ManifestDatastore { DatastoreName = "sql", DatastoreId = "ds-sql" },
        ];

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = sourceWithNbsp,
                TargetId = "ds-sql",
                RelationshipType = RelationshipType.ReadsFrom,
            },
        ];

        List<ManifestRelationship> filtered = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            services,
            datastores,
            relationships);

        filtered.Should().ContainSingle();
    }

    [Fact]
    public void FilterKnownRelationships_keeps_relationship_when_source_endpoint_has_zero_width_format_character()
    {
        const string sourceWithZeroWidth = "svc\u200B-api";

        List<ManifestService> services =
        [
            new ManifestService { ServiceName = "api", ServiceId = "svc-api" },
        ];

        List<ManifestDatastore> datastores =
        [
            new ManifestDatastore { DatastoreName = "sql", DatastoreId = "ds-sql" },
        ];

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = sourceWithZeroWidth,
                TargetId = "ds-sql",
                RelationshipType = RelationshipType.ReadsFrom,
            },
        ];

        List<ManifestRelationship> filtered = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            services,
            datastores,
            relationships);

        filtered.Should().ContainSingle();
    }

    [Fact]
    public void FilterKnownRelationships_returns_empty_when_relationships_are_null_or_empty()
    {
        List<ManifestService> services =
        [
            new ManifestService { ServiceName = "api", ServiceId = "svc-api" },
        ];

        List<ManifestDatastore> datastores =
        [
            new ManifestDatastore { DatastoreName = "sql", DatastoreId = "ds-sql" },
        ];

        TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(services, datastores, null)
            .Should()
            .BeEmpty();
        TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(services, datastores, [])
            .Should()
            .BeEmpty();
    }

    [Fact]
    public void FilterKnownRelationships_drops_relationship_when_source_endpoint_is_unknown()
    {
        List<ManifestService> services =
        [
            new ManifestService { ServiceName = "api", ServiceId = "svc-api" },
        ];

        List<ManifestDatastore> datastores =
        [
            new ManifestDatastore { DatastoreName = "sql", DatastoreId = "ds-sql" },
        ];

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = "svc-missing",
                TargetId = "ds-sql",
                RelationshipType = RelationshipType.ReadsFrom,
            },
        ];

        List<ManifestRelationship> filtered = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            services,
            datastores,
            relationships);

        filtered.Should().BeEmpty();
    }

    [Fact]
    public void AddManifestServiceEndpointKeys_registers_synthetic_key_from_service_name()
    {
        HashSet<string> endpointKeys = new(StringComparer.OrdinalIgnoreCase);
        ManifestService service = new()
        {
            ServiceName = "payments-api",
            ServiceId = "   ",
            ServiceType = ServiceType.Api,
            RuntimePlatform = RuntimePlatform.AppService
        };

        TopologyProposalRelationshipEndpointIndex.AddManifestServiceEndpointKeys(endpointKeys, service);

        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown("payments-api", endpointKeys).Should().BeTrue();
        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown("svc-payments-api", endpointKeys).Should().BeTrue();
    }

    [Fact]
    public void AddManifestDatastoreEndpointKeys_registers_synthetic_key_from_datastore_name()
    {
        HashSet<string> endpointKeys = new(StringComparer.OrdinalIgnoreCase);
        ManifestDatastore datastore = new()
        {
            DatastoreName = "orders",
            DatastoreId = "   ",
            DatastoreType = DatastoreType.Sql,
            RuntimePlatform = RuntimePlatform.SqlServer
        };

        TopologyProposalRelationshipEndpointIndex.AddManifestDatastoreEndpointKeys(endpointKeys, datastore);

        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown("orders", endpointKeys).Should().BeTrue();
        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown("ds-orders", endpointKeys).Should().BeTrue();
    }

    [Fact]
    public void CollectKnownEndpointKeys_returns_empty_set_when_manifest_lists_are_empty()
    {
        HashSet<string> keys =
            TopologyProposalRelationshipEndpointIndex.CollectKnownEndpointKeys([], []);

        keys.Should().BeEmpty();
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForService_returns_false_when_only_requirement_node_shares_label()
    {
        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "req-1",
                NodeType = GraphNodeTypes.Requirement,
                Label = "api",
                Properties = new()
            }
        ];

        ManifestService service = new() { ServiceName = "api", ServiceId = "svc-proposed" };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForService(service, graphNodes, out string nodeId)
            .Should()
            .BeFalse();

        nodeId.Should().BeEmpty();
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForDatastore_returns_false_when_only_requirement_node_shares_label()
    {
        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "req-1",
                NodeType = GraphNodeTypes.Requirement,
                Label = "sql",
                Properties = new()
            }
        ];

        ManifestDatastore datastore = new() { DatastoreName = "sql", DatastoreId = "ds-proposed" };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForDatastore(datastore, graphNodes, out string nodeId)
            .Should()
            .BeFalse();

        nodeId.Should().BeEmpty();
    }

    [Fact]
    public void CollectKnownEndpointKeys_includes_manifest_names_ids_and_synthetic_aliases()
    {
        List<ManifestService> services =
        [
            new ManifestService { ServiceName = "api", ServiceId = "svc-api" },
        ];

        List<ManifestDatastore> datastores =
        [
            new ManifestDatastore { DatastoreName = "sql", DatastoreId = "ds-sql" },
        ];

        HashSet<string> keys = TopologyProposalRelationshipEndpointIndex.CollectKnownEndpointKeys(services, datastores);

        keys.Should().Contain("api");
        keys.Should().Contain("svc-api");
        keys.Should().Contain("sql");
        keys.Should().Contain("ds-sql");
        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown("svc-api", keys).Should().BeTrue();
        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown("ds-sql", keys).Should().BeTrue();
    }

    [Fact]
    public void FilterKnownRelationships_keeps_relationship_when_endpoints_exist_only_in_additional_keys()
    {
        List<ManifestService> services = [];
        List<ManifestDatastore> datastores = [];

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = "svc-inventoried",
                TargetId = "ds-inventoried",
                RelationshipType = RelationshipType.ReadsFrom,
            },
        ];

        List<ManifestRelationship> withoutAdditional = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            services,
            datastores,
            relationships);

        withoutAdditional.Should().BeEmpty();

        List<ManifestRelationship> withAdditional = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            ["svc-inventoried", "ds-inventoried"],
            services,
            datastores,
            relationships);

        withAdditional.Should().ContainSingle(relationship =>
            relationship.SourceId == "svc-inventoried" && relationship.TargetId == "ds-inventoried");
    }

    [Fact]
    public void RelationshipEndpointsAreKnown_requires_both_source_and_target_in_known_set()
    {
        HashSet<string> knownEndpointKeys = new(StringComparer.OrdinalIgnoreCase)
        {
            "svc-api",
            "ds-sql",
        };

        ManifestRelationship bothKnown = new()
        {
            SourceId = "svc-api",
            TargetId = "ds-sql",
            RelationshipType = RelationshipType.ReadsFrom,
        };

        TopologyProposalRelationshipEndpointIndex.RelationshipEndpointsAreKnown(bothKnown, knownEndpointKeys)
            .Should()
            .BeTrue();

        ManifestRelationship unknownTarget = new()
        {
            SourceId = "svc-api",
            TargetId = "ds-missing",
            RelationshipType = RelationshipType.ReadsFrom,
        };

        TopologyProposalRelationshipEndpointIndex.RelationshipEndpointsAreKnown(unknownTarget, knownEndpointKeys)
            .Should()
            .BeFalse();
    }

    [Fact]
    public void TryClaimService_returns_false_when_name_id_or_synthetic_already_claimed()
    {
        HashSet<string> claimed = new(StringComparer.OrdinalIgnoreCase);

        ManifestService first = new() { ServiceName = "api", ServiceId = "svc-api" };

        TopologyProposalRelationshipEndpointIndex.TryClaimService(first, claimed).Should().BeTrue();

        ManifestService duplicateName = new() { ServiceName = "api", ServiceId = "svc-other" };

        TopologyProposalRelationshipEndpointIndex.TryClaimService(duplicateName, claimed).Should().BeFalse();

        ManifestService duplicateId = new() { ServiceName = "other", ServiceId = "svc-api" };

        TopologyProposalRelationshipEndpointIndex.TryClaimService(duplicateId, claimed).Should().BeFalse();

        ManifestService duplicateSynthetic = new() { ServiceName = "api", ServiceId = "other-id" };

        TopologyProposalRelationshipEndpointIndex.TryClaimService(duplicateSynthetic, claimed).Should().BeFalse();
    }

    [Fact]
    public void TryClaimService_returns_false_when_terraform_instance_key_differs_only_by_string_literal_quotes()
    {
        const string rootTerraformAddress = "azurerm_app_service.main";

        HashSet<string> claimed = new(StringComparer.OrdinalIgnoreCase);

        ManifestService unquotedIndex = new()
        {
            ServiceName = "api-a",
            ServiceId = $"{rootTerraformAddress}[0]",
        };

        TopologyProposalRelationshipEndpointIndex.TryClaimService(unquotedIndex, claimed).Should().BeTrue();

        ManifestService quotedIndex = new()
        {
            ServiceName = "api-b",
            ServiceId = $"{rootTerraformAddress}[\"0\"]",
        };

        TopologyProposalRelationshipEndpointIndex.TryClaimService(quotedIndex, claimed).Should().BeFalse();
    }

    [Fact]
    public void TryClaimDatastore_returns_false_when_terraform_instance_key_differs_only_by_string_literal_quotes()
    {
        const string rootTerraformAddress = "azurerm_storage_account.sa";

        HashSet<string> claimed = new(StringComparer.OrdinalIgnoreCase);

        ManifestDatastore unquotedIndex = new()
        {
            DatastoreName = "store-a",
            DatastoreId = $"{rootTerraformAddress}[0]",
        };

        TopologyProposalRelationshipEndpointIndex.TryClaimDatastore(unquotedIndex, claimed).Should().BeTrue();

        ManifestDatastore quotedIndex = new()
        {
            DatastoreName = "store-b",
            DatastoreId = $"{rootTerraformAddress}[\"0\"]",
        };

        TopologyProposalRelationshipEndpointIndex.TryClaimDatastore(quotedIndex, claimed).Should().BeFalse();
    }

    [Fact]
    public void TryClaimDatastore_returns_false_when_name_id_or_synthetic_already_claimed()
    {
        HashSet<string> claimed = new(StringComparer.OrdinalIgnoreCase);

        ManifestDatastore first = new() { DatastoreName = "sql", DatastoreId = "ds-sql" };

        TopologyProposalRelationshipEndpointIndex.TryClaimDatastore(first, claimed).Should().BeTrue();

        ManifestDatastore duplicateName = new() { DatastoreName = "sql", DatastoreId = "ds-other" };

        TopologyProposalRelationshipEndpointIndex.TryClaimDatastore(duplicateName, claimed).Should().BeFalse();
    }

    [Fact]
    public void TryClaimService_returns_false_when_service_name_and_id_are_blank()
    {
        HashSet<string> claimed = new(StringComparer.OrdinalIgnoreCase);

        ManifestService blank = new() { ServiceName = "   ", ServiceId = "   " };

        TopologyProposalRelationshipEndpointIndex.TryClaimService(blank, claimed).Should().BeFalse();
        claimed.Should().BeEmpty();
    }

    [Fact]
    public void IsRenameAliasService_returns_true_when_accepted_service_shares_id_but_differs_name()
    {
        List<ManifestService> accepted =
        [
            new ManifestService { ServiceName = "api", ServiceId = "svc-api" },
        ];

        ManifestService rename = new() { ServiceName = "billing-api", ServiceId = "svc-api" };

        TopologyProposalRelationshipEndpointIndex.IsRenameAliasService(rename, accepted).Should().BeTrue();
    }

    [Fact]
    public void IsRenameAliasService_returns_false_when_no_accepted_service_matches_id()
    {
        List<ManifestService> accepted =
        [
            new ManifestService { ServiceName = "api", ServiceId = "svc-api" },
        ];

        ManifestService unrelated = new() { ServiceName = "worker", ServiceId = "svc-worker" };

        TopologyProposalRelationshipEndpointIndex.IsRenameAliasService(unrelated, accepted).Should().BeFalse();
    }

    [Fact]
    public void IsRenameAliasService_treats_padded_service_ids_as_same_id()
    {
        List<ManifestService> accepted =
        [
            new ManifestService { ServiceName = "api", ServiceId = "  svc-api  " },
        ];

        ManifestService rename = new() { ServiceName = "billing-api", ServiceId = "svc-api" };

        TopologyProposalRelationshipEndpointIndex.IsRenameAliasService(rename, accepted).Should().BeTrue();
    }

    [Fact]
    public void IsRenameAliasDatastore_returns_true_when_accepted_datastore_shares_id_but_differs_name()
    {
        List<ManifestDatastore> accepted =
        [
            new ManifestDatastore { DatastoreName = "sql", DatastoreId = "ds-sql" },
        ];

        ManifestDatastore rename = new() { DatastoreName = "orders-db", DatastoreId = "ds-sql" };

        TopologyProposalRelationshipEndpointIndex.IsRenameAliasDatastore(rename, accepted).Should().BeTrue();
    }

    [Fact]
    public void IsRenameAliasService_returns_false_when_accepted_service_has_same_id_and_name()
    {
        List<ManifestService> accepted =
        [
            new ManifestService { ServiceName = "api", ServiceId = "svc-api" },
        ];

        ManifestService duplicate = new() { ServiceName = "api", ServiceId = "svc-api" };

        TopologyProposalRelationshipEndpointIndex.IsRenameAliasService(duplicate, accepted).Should().BeFalse();
    }

    [Fact]
    public void TryClaimDatastore_returns_false_when_datastore_name_and_id_are_blank()
    {
        HashSet<string> claimed = new(StringComparer.OrdinalIgnoreCase);

        ManifestDatastore blank = new() { DatastoreName = "   ", DatastoreId = "   " };

        TopologyProposalRelationshipEndpointIndex.TryClaimDatastore(blank, claimed).Should().BeFalse();
        claimed.Should().BeEmpty();
    }

    [Fact]
    public void AddDeclaredManifestServiceEndpointAliases_registers_name_id_and_synthetic_keys()
    {
        Dictionary<string, string> aliases = new(StringComparer.OrdinalIgnoreCase);

        ManifestService service = new() { ServiceName = "billing-api", ServiceId = "svc-billing" };

        TopologyProposalRelationshipEndpointIndex.AddDeclaredManifestServiceEndpointAliases(aliases, service);

        aliases["billing-api"].Should().Be("svc-billing");
        aliases["svc-billing"].Should().Be("svc-billing");
        aliases["svc-billing-api"].Should().Be("svc-billing");
    }

    [Fact]
    public void BuildDeclaredEndpointCanonicalMap_keeps_first_service_name_mapping_when_duplicate_service_names_have_different_ids()
    {
        List<ManifestService> services =
        [
            new() { ServiceName = "api", ServiceId = "svc-first" },
            new() { ServiceName = "api", ServiceId = "svc-second" },
        ];

        Dictionary<string, string> canonical =
            TopologyProposalRelationshipEndpointIndex.BuildDeclaredEndpointCanonicalMap(services, []);

        canonical["api"].Should().Be("svc-first");
        canonical["svc-first"].Should().Be("svc-first");
        canonical["svc-second"].Should().Be("svc-second");
    }

    [Fact]
    public void AddDeclaredManifestDatastoreEndpointAliases_registers_name_id_and_synthetic_keys()
    {
        Dictionary<string, string> aliases = new(StringComparer.OrdinalIgnoreCase);

        ManifestDatastore datastore = new() { DatastoreName = "orders-db", DatastoreId = "ds-orders" };

        TopologyProposalRelationshipEndpointIndex.AddDeclaredManifestDatastoreEndpointAliases(aliases, datastore);

        aliases["orders-db"].Should().Be("ds-orders");
        aliases["ds-orders"].Should().Be("ds-orders");
        aliases["ds-orders-db"].Should().Be("ds-orders");
    }

    [Fact]
    public void EndpointKeyIsKnown_resolves_arm_resource_id_via_normalization()
    {
        const string canonicalArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";
        const string mixedCaseArmId =
            "/subscriptions/SUB/resourceGroups/RG/providers/Microsoft.Web/sites/api-app";

        HashSet<string> knownEndpointKeys = new(StringComparer.OrdinalIgnoreCase) { canonicalArmId };

        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown(mixedCaseArmId, knownEndpointKeys)
            .Should()
            .BeTrue();
    }

    [Fact]
    public void IsRenameAliasDatastore_returns_false_when_accepted_datastore_has_same_id_and_name()
    {
        List<ManifestDatastore> accepted =
        [
            new ManifestDatastore { DatastoreName = "sql", DatastoreId = "ds-sql" },
        ];

        ManifestDatastore duplicate = new() { DatastoreName = "sql", DatastoreId = "ds-sql" };

        TopologyProposalRelationshipEndpointIndex.IsRenameAliasDatastore(duplicate, accepted).Should().BeFalse();
    }

    [Fact]
    public void AddManifestServiceEndpointAliases_maps_inventoried_graph_node_for_service_name()
    {
        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "svc-inventoried",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "api",
                Category = GraphTopologyCategories.Compute,
                Properties = new()
            }
        ];

        Dictionary<string, string> aliases = new(StringComparer.OrdinalIgnoreCase);

        ManifestService service = new() { ServiceName = "api", ServiceId = "svc-proposed" };

        TopologyProposalRelationshipEndpointIndex.AddManifestServiceEndpointAliases(aliases, service, graphNodes);

        aliases["api"].Should().Be("svc-inventoried");
        aliases["svc-proposed"].Should().Be("svc-inventoried");
        aliases["svc-api"].Should().Be("svc-inventoried");
    }

    [Fact]
    public void AddManifestDatastoreEndpointAliases_maps_inventoried_graph_node_for_datastore_name()
    {
        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "ds-inventoried",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "sql",
                Category = GraphTopologyCategories.Data,
                Properties = new()
            }
        ];

        Dictionary<string, string> aliases = new(StringComparer.OrdinalIgnoreCase);

        ManifestDatastore datastore = new() { DatastoreName = "sql", DatastoreId = "ds-proposed" };

        TopologyProposalRelationshipEndpointIndex.AddManifestDatastoreEndpointAliases(aliases, datastore, graphNodes);

        aliases["sql"].Should().Be("ds-inventoried");
        aliases["ds-proposed"].Should().Be("ds-inventoried");
        aliases["ds-sql"].Should().Be("ds-inventoried");
    }

    [Fact]
    public void AddManifestServiceEndpointAliases_maps_inventoried_graph_node_when_service_id_matches_arm_source_id_case_insensitively()
    {
        const string armSourceId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "svc-inventoried",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "other",
                Category = GraphTopologyCategories.Compute,
                SourceType = "ARM",
                SourceId = armSourceId,
                Properties = new()
            }
        ];

        Dictionary<string, string> aliases = new(StringComparer.OrdinalIgnoreCase);

        ManifestService service = new()
        {
            ServiceName = "api",
            ServiceId = armSourceId.ToUpperInvariant()
        };

        TopologyProposalRelationshipEndpointIndex.AddManifestServiceEndpointAliases(aliases, service, graphNodes);

        aliases[armSourceId.ToUpperInvariant()].Should().Be("svc-inventoried");
    }

    [Fact]
    public void AddManifestDatastoreEndpointAliases_maps_inventoried_graph_node_when_datastore_id_matches_arm_source_id_case_insensitively()
    {
        const string armSourceId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "ds-inventoried",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "other",
                Category = GraphTopologyCategories.Data,
                SourceType = "ARM",
                SourceId = armSourceId,
                Properties = new()
            }
        ];

        Dictionary<string, string> aliases = new(StringComparer.OrdinalIgnoreCase);

        ManifestDatastore datastore = new()
        {
            DatastoreName = "sql",
            DatastoreId = armSourceId.ToUpperInvariant()
        };

        TopologyProposalRelationshipEndpointIndex.AddManifestDatastoreEndpointAliases(aliases, datastore, graphNodes);

        aliases[armSourceId.ToUpperInvariant()].Should().Be("ds-inventoried");
    }

    [Fact]
    public void AddManifestServiceEndpointAliases_maps_inventoried_graph_node_when_service_name_matches_arm_source_id_case_insensitively()
    {
        const string armSourceId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "svc-inventoried",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "other",
                Category = GraphTopologyCategories.Compute,
                SourceType = "ARM",
                SourceId = armSourceId,
                Properties = new()
            }
        ];

        Dictionary<string, string> aliases = new(StringComparer.OrdinalIgnoreCase);

        ManifestService service = new()
        {
            ServiceName = armSourceId.ToUpperInvariant(),
            ServiceId = "svc-proposed"
        };

        TopologyProposalRelationshipEndpointIndex.AddManifestServiceEndpointAliases(aliases, service, graphNodes);

        aliases[armSourceId.ToUpperInvariant()].Should().Be("svc-inventoried");
    }

    [Fact]
    public void AddManifestDatastoreEndpointAliases_maps_inventoried_graph_node_when_datastore_name_matches_arm_source_id_case_insensitively()
    {
        const string armSourceId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "ds-inventoried",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "other",
                Category = GraphTopologyCategories.Data,
                SourceType = "ARM",
                SourceId = armSourceId,
                Properties = new()
            }
        ];

        Dictionary<string, string> aliases = new(StringComparer.OrdinalIgnoreCase);

        ManifestDatastore datastore = new()
        {
            DatastoreName = armSourceId.ToUpperInvariant(),
            DatastoreId = "ds-proposed"
        };

        TopologyProposalRelationshipEndpointIndex.AddManifestDatastoreEndpointAliases(aliases, datastore, graphNodes);

        aliases[armSourceId.ToUpperInvariant()].Should().Be("ds-inventoried");
    }

    [Fact]
    public void AddManifestServiceEndpointAliases_maps_inventoried_graph_node_when_service_name_matches_arm_resource_id_property_case_insensitively()
    {
        const string armResourceId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "svc-inventoried",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "other",
                Category = GraphTopologyCategories.Compute,
                Properties = new Dictionary<string, string> { ["resourceId"] = armResourceId }
            }
        ];

        Dictionary<string, string> aliases = new(StringComparer.OrdinalIgnoreCase);

        ManifestService service = new()
        {
            ServiceName = armResourceId.ToUpperInvariant(),
            ServiceId = "svc-proposed"
        };

        TopologyProposalRelationshipEndpointIndex.AddManifestServiceEndpointAliases(aliases, service, graphNodes);

        aliases[armResourceId.ToUpperInvariant()].Should().Be("svc-inventoried");
    }

    [Fact]
    public void AddManifestDatastoreEndpointAliases_maps_inventoried_graph_node_when_datastore_name_matches_arm_resource_id_property_case_insensitively()
    {
        const string armResourceId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "ds-inventoried",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "other",
                Category = GraphTopologyCategories.Data,
                Properties = new Dictionary<string, string> { ["resourceId"] = armResourceId }
            }
        ];

        Dictionary<string, string> aliases = new(StringComparer.OrdinalIgnoreCase);

        ManifestDatastore datastore = new()
        {
            DatastoreName = armResourceId.ToUpperInvariant(),
            DatastoreId = "ds-proposed"
        };

        TopologyProposalRelationshipEndpointIndex.AddManifestDatastoreEndpointAliases(aliases, datastore, graphNodes);

        aliases[armResourceId.ToUpperInvariant()].Should().Be("ds-inventoried");
    }

    [Fact]
    public void AddManifestServiceEndpointAliases_maps_inventoried_graph_node_when_service_id_matches_arm_resource_id_property_case_insensitively()
    {
        const string armResourceId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "svc-inventoried",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "other",
                Category = GraphTopologyCategories.Compute,
                Properties = new Dictionary<string, string> { ["resourceId"] = armResourceId }
            }
        ];

        Dictionary<string, string> aliases = new(StringComparer.OrdinalIgnoreCase);

        ManifestService service = new()
        {
            ServiceName = "api",
            ServiceId = armResourceId.ToUpperInvariant()
        };

        TopologyProposalRelationshipEndpointIndex.AddManifestServiceEndpointAliases(aliases, service, graphNodes);

        aliases[armResourceId.ToUpperInvariant()].Should().Be("svc-inventoried");
    }

    [Fact]
    public void AddManifestDatastoreEndpointAliases_maps_inventoried_graph_node_when_datastore_id_matches_arm_resource_id_property_case_insensitively()
    {
        const string armResourceId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "ds-inventoried",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "other",
                Category = GraphTopologyCategories.Data,
                Properties = new Dictionary<string, string> { ["resourceId"] = armResourceId }
            }
        ];

        Dictionary<string, string> aliases = new(StringComparer.OrdinalIgnoreCase);

        ManifestDatastore datastore = new()
        {
            DatastoreName = "sql",
            DatastoreId = armResourceId.ToUpperInvariant()
        };

        TopologyProposalRelationshipEndpointIndex.AddManifestDatastoreEndpointAliases(aliases, datastore, graphNodes);

        aliases[armResourceId.ToUpperInvariant()].Should().Be("ds-inventoried");
    }

    [Fact]
    public void AddManifestServiceEndpointAliases_maps_inventoried_graph_node_when_service_name_matches_tf_id_property_case_insensitively()
    {
        const string armResourceId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "svc-inventoried",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "other",
                Category = GraphTopologyCategories.Compute,
                Properties = new Dictionary<string, string> { ["tf.id"] = armResourceId }
            }
        ];

        Dictionary<string, string> aliases = new(StringComparer.OrdinalIgnoreCase);

        ManifestService service = new()
        {
            ServiceName = armResourceId.ToUpperInvariant(),
            ServiceId = "svc-proposed"
        };

        TopologyProposalRelationshipEndpointIndex.AddManifestServiceEndpointAliases(aliases, service, graphNodes);

        aliases[armResourceId.ToUpperInvariant()].Should().Be("svc-inventoried");
    }

    [Fact]
    public void AddManifestDatastoreEndpointAliases_maps_inventoried_graph_node_when_datastore_name_matches_tf_id_property_case_insensitively()
    {
        const string armResourceId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "ds-inventoried",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "other",
                Category = GraphTopologyCategories.Data,
                Properties = new Dictionary<string, string> { ["tf.id"] = armResourceId }
            }
        ];

        Dictionary<string, string> aliases = new(StringComparer.OrdinalIgnoreCase);

        ManifestDatastore datastore = new()
        {
            DatastoreName = armResourceId.ToUpperInvariant(),
            DatastoreId = "ds-proposed"
        };

        TopologyProposalRelationshipEndpointIndex.AddManifestDatastoreEndpointAliases(aliases, datastore, graphNodes);

        aliases[armResourceId.ToUpperInvariant()].Should().Be("ds-inventoried");
    }

    [Fact]
    public void AddManifestServiceEndpointAliases_maps_inventoried_graph_node_when_service_id_matches_tf_id_property_case_insensitively()
    {
        const string armResourceId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "svc-inventoried",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "other",
                Category = GraphTopologyCategories.Compute,
                Properties = new Dictionary<string, string> { ["tf.id"] = armResourceId }
            }
        ];

        Dictionary<string, string> aliases = new(StringComparer.OrdinalIgnoreCase);

        ManifestService service = new()
        {
            ServiceName = "api",
            ServiceId = armResourceId.ToUpperInvariant()
        };

        TopologyProposalRelationshipEndpointIndex.AddManifestServiceEndpointAliases(aliases, service, graphNodes);

        aliases[armResourceId.ToUpperInvariant()].Should().Be("svc-inventoried");
    }

    [Fact]
    public void AddManifestDatastoreEndpointAliases_maps_inventoried_graph_node_when_datastore_id_matches_tf_id_property_case_insensitively()
    {
        const string armResourceId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "ds-inventoried",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "other",
                Category = GraphTopologyCategories.Data,
                Properties = new Dictionary<string, string> { ["tf.id"] = armResourceId }
            }
        ];

        Dictionary<string, string> aliases = new(StringComparer.OrdinalIgnoreCase);

        ManifestDatastore datastore = new()
        {
            DatastoreName = "sql",
            DatastoreId = armResourceId.ToUpperInvariant()
        };

        TopologyProposalRelationshipEndpointIndex.AddManifestDatastoreEndpointAliases(aliases, datastore, graphNodes);

        aliases[armResourceId.ToUpperInvariant()].Should().Be("ds-inventoried");
    }

    [Fact]
    public void AddManifestServiceEndpointAliases_maps_inventoried_graph_node_when_service_name_matches_tf_resource_id_property_case_insensitively()
    {
        const string armResourceId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "svc-inventoried",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "other",
                Category = GraphTopologyCategories.Compute,
                Properties = new Dictionary<string, string> { ["tf.resource_id"] = armResourceId }
            }
        ];

        Dictionary<string, string> aliases = new(StringComparer.OrdinalIgnoreCase);

        ManifestService service = new()
        {
            ServiceName = armResourceId.ToUpperInvariant(),
            ServiceId = "svc-proposed"
        };

        TopologyProposalRelationshipEndpointIndex.AddManifestServiceEndpointAliases(aliases, service, graphNodes);

        aliases[armResourceId.ToUpperInvariant()].Should().Be("svc-inventoried");
    }

    [Fact]
    public void AddManifestDatastoreEndpointAliases_maps_inventoried_graph_node_when_datastore_name_matches_tf_resource_id_property_case_insensitively()
    {
        const string armResourceId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "ds-inventoried",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "other",
                Category = GraphTopologyCategories.Data,
                Properties = new Dictionary<string, string> { ["tf.resource_id"] = armResourceId }
            }
        ];

        Dictionary<string, string> aliases = new(StringComparer.OrdinalIgnoreCase);

        ManifestDatastore datastore = new()
        {
            DatastoreName = armResourceId.ToUpperInvariant(),
            DatastoreId = "ds-proposed"
        };

        TopologyProposalRelationshipEndpointIndex.AddManifestDatastoreEndpointAliases(aliases, datastore, graphNodes);

        aliases[armResourceId.ToUpperInvariant()].Should().Be("ds-inventoried");
    }

    [Fact]
    public void AddManifestServiceEndpointAliases_maps_inventoried_graph_node_when_service_id_matches_tf_resource_id_property_case_insensitively()
    {
        const string armResourceId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "svc-inventoried",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "other",
                Category = GraphTopologyCategories.Compute,
                Properties = new Dictionary<string, string> { ["tf.resource_id"] = armResourceId }
            }
        ];

        Dictionary<string, string> aliases = new(StringComparer.OrdinalIgnoreCase);

        ManifestService service = new()
        {
            ServiceName = "api",
            ServiceId = armResourceId.ToUpperInvariant()
        };

        TopologyProposalRelationshipEndpointIndex.AddManifestServiceEndpointAliases(aliases, service, graphNodes);

        aliases[armResourceId.ToUpperInvariant()].Should().Be("svc-inventoried");
    }

    [Fact]
    public void AddManifestDatastoreEndpointAliases_maps_inventoried_graph_node_when_datastore_id_matches_tf_resource_id_property_case_insensitively()
    {
        const string armResourceId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "ds-inventoried",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "other",
                Category = GraphTopologyCategories.Data,
                Properties = new Dictionary<string, string> { ["tf.resource_id"] = armResourceId }
            }
        ];

        Dictionary<string, string> aliases = new(StringComparer.OrdinalIgnoreCase);

        ManifestDatastore datastore = new()
        {
            DatastoreName = "sql",
            DatastoreId = armResourceId.ToUpperInvariant()
        };

        TopologyProposalRelationshipEndpointIndex.AddManifestDatastoreEndpointAliases(aliases, datastore, graphNodes);

        aliases[armResourceId.ToUpperInvariant()].Should().Be("ds-inventoried");
    }

    [Fact]
    public void IsRenameAliasService_returns_false_when_candidate_name_or_id_is_blank()
    {
        List<ManifestService> accepted =
        [
            new ManifestService { ServiceName = "api", ServiceId = "svc-api" },
        ];

        ManifestService blankName = new() { ServiceName = "   ", ServiceId = "svc-api" };

        TopologyProposalRelationshipEndpointIndex.IsRenameAliasService(blankName, accepted).Should().BeFalse();

        ManifestService blankId = new() { ServiceName = "billing-api", ServiceId = "   " };

        TopologyProposalRelationshipEndpointIndex.IsRenameAliasService(blankId, accepted).Should().BeFalse();
    }

    [Fact]
    public void AddGraphNodeEndpointKeys_includes_arm_resource_id_from_topology_node_properties()
    {
        const string canonicalArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";
        const string mixedCaseArmId =
            "/subscriptions/SUB/resourceGroups/RG/providers/Microsoft.Sql/servers/sql-srv";

        HashSet<string> knownEndpointKeys = new(StringComparer.OrdinalIgnoreCase);

        GraphNode node = new()
        {
            NodeId = "ds-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "sql",
            Category = GraphTopologyCategories.Data,
            Properties = new Dictionary<string, string> { ["resourceId"] = canonicalArmId }
        };

        TopologyProposalRelationshipEndpointIndex.AddGraphNodeEndpointKeys(knownEndpointKeys, node);

        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown(mixedCaseArmId, knownEndpointKeys)
            .Should()
            .BeTrue();
    }

    [Fact]
    public void FilterKnownRelationships_keeps_relationship_when_arm_endpoints_exist_only_in_additional_keys()
    {
        const string sourceArm =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";
        const string targetArm =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";

        List<ManifestService> services = [];
        List<ManifestDatastore> datastores = [];

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = sourceArm,
                TargetId = targetArm,
                RelationshipType = RelationshipType.ReadsFrom,
            },
        ];

        List<ManifestRelationship> filtered = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            [sourceArm, targetArm],
            services,
            datastores,
            relationships);

        filtered.Should().ContainSingle(relationship =>
            relationship.SourceId == sourceArm && relationship.TargetId == targetArm);
    }

    [Fact]
    public void FilterKnownRelationships_keeps_relationship_when_arm_endpoints_exist_only_in_additional_keys_built_from_graph_tf_id_properties()
    {
        const string sourceArm =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";
        const string targetArm =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";

        GraphNode compute = new()
        {
            NodeId = "svc-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "api",
            Category = GraphTopologyCategories.Compute,
            Properties = new Dictionary<string, string> { ["tf.id"] = sourceArm }
        };

        GraphNode data = new()
        {
            NodeId = "ds-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "sql",
            Category = GraphTopologyCategories.Data,
            Properties = new Dictionary<string, string> { ["tf.id"] = targetArm }
        };

        HashSet<string> additionalKeys = new(StringComparer.OrdinalIgnoreCase);
        TopologyProposalRelationshipEndpointIndex.AddGraphNodeEndpointKeys(additionalKeys, compute);
        TopologyProposalRelationshipEndpointIndex.AddGraphNodeEndpointKeys(additionalKeys, data);

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = sourceArm.ToUpperInvariant(),
                TargetId = targetArm.ToUpperInvariant(),
                RelationshipType = RelationshipType.ReadsFrom,
            },
        ];

        List<ManifestRelationship> filtered = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            additionalKeys,
            [],
            [],
            relationships);

        filtered.Should().ContainSingle(relationship =>
            relationship.SourceId == sourceArm.ToUpperInvariant() && relationship.TargetId == targetArm.ToUpperInvariant());
    }

    [Fact]
    public void FilterKnownRelationships_keeps_relationship_when_arm_endpoints_exist_only_in_additional_keys_built_from_graph_tf_resource_id_properties()
    {
        const string sourceArm =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";
        const string targetArm =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";

        GraphNode compute = new()
        {
            NodeId = "svc-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "api",
            Category = GraphTopologyCategories.Compute,
            Properties = new Dictionary<string, string> { ["tf.resource_id"] = sourceArm }
        };

        GraphNode data = new()
        {
            NodeId = "ds-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "sql",
            Category = GraphTopologyCategories.Data,
            Properties = new Dictionary<string, string> { ["tf.resource_id"] = targetArm }
        };

        HashSet<string> additionalKeys = new(StringComparer.OrdinalIgnoreCase);
        TopologyProposalRelationshipEndpointIndex.AddGraphNodeEndpointKeys(additionalKeys, compute);
        TopologyProposalRelationshipEndpointIndex.AddGraphNodeEndpointKeys(additionalKeys, data);

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = sourceArm.ToUpperInvariant(),
                TargetId = targetArm.ToUpperInvariant(),
                RelationshipType = RelationshipType.ReadsFrom,
            },
        ];

        List<ManifestRelationship> filtered = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            additionalKeys,
            [],
            [],
            relationships);

        filtered.Should().ContainSingle(relationship =>
            relationship.SourceId == sourceArm.ToUpperInvariant() && relationship.TargetId == targetArm.ToUpperInvariant());
    }

    [Fact]
    public void FilterKnownRelationships_keeps_relationship_when_arm_endpoints_exist_only_in_additional_keys_built_from_graph_resourceId_properties()
    {
        const string sourceArm =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";
        const string targetArm =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";

        GraphNode compute = new()
        {
            NodeId = "svc-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "api",
            Category = GraphTopologyCategories.Compute,
            Properties = new Dictionary<string, string> { ["resourceId"] = sourceArm }
        };

        GraphNode data = new()
        {
            NodeId = "ds-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "sql",
            Category = GraphTopologyCategories.Data,
            Properties = new Dictionary<string, string> { ["resourceId"] = targetArm }
        };

        HashSet<string> additionalKeys = new(StringComparer.OrdinalIgnoreCase);
        TopologyProposalRelationshipEndpointIndex.AddGraphNodeEndpointKeys(additionalKeys, compute);
        TopologyProposalRelationshipEndpointIndex.AddGraphNodeEndpointKeys(additionalKeys, data);

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = sourceArm.ToUpperInvariant(),
                TargetId = targetArm.ToUpperInvariant(),
                RelationshipType = RelationshipType.ReadsFrom,
            },
        ];

        List<ManifestRelationship> filtered = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            additionalKeys,
            [],
            [],
            relationships);

        filtered.Should().ContainSingle(relationship =>
            relationship.SourceId == sourceArm.ToUpperInvariant() && relationship.TargetId == targetArm.ToUpperInvariant());
    }

    [Fact]
    public void FilterKnownRelationships_keeps_relationship_when_arm_endpoints_exist_only_in_additional_keys_built_from_mixed_resourceId_and_tf_id_graph_properties()
    {
        const string sourceArm =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";
        const string targetArm =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";

        GraphNode compute = new()
        {
            NodeId = "svc-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "api",
            Category = GraphTopologyCategories.Compute,
            Properties = new Dictionary<string, string> { ["resourceId"] = sourceArm }
        };

        GraphNode data = new()
        {
            NodeId = "ds-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "sql",
            Category = GraphTopologyCategories.Data,
            Properties = new Dictionary<string, string> { ["tf.id"] = targetArm }
        };

        HashSet<string> additionalKeys = new(StringComparer.OrdinalIgnoreCase);
        TopologyProposalRelationshipEndpointIndex.AddGraphNodeEndpointKeys(additionalKeys, compute);
        TopologyProposalRelationshipEndpointIndex.AddGraphNodeEndpointKeys(additionalKeys, data);

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = sourceArm.ToUpperInvariant(),
                TargetId = targetArm.ToUpperInvariant(),
                RelationshipType = RelationshipType.ReadsFrom,
            },
        ];

        List<ManifestRelationship> filtered = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            additionalKeys,
            [],
            [],
            relationships);

        filtered.Should().ContainSingle(relationship =>
            relationship.SourceId == sourceArm.ToUpperInvariant() && relationship.TargetId == targetArm.ToUpperInvariant());
    }

    [Fact]
    public void FilterKnownRelationships_keeps_relationship_when_arm_endpoints_exist_only_in_additional_keys_built_from_mixed_resourceId_and_tf_resource_id_graph_properties()
    {
        const string sourceArm =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";
        const string targetArm =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";

        GraphNode compute = new()
        {
            NodeId = "svc-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "api",
            Category = GraphTopologyCategories.Compute,
            Properties = new Dictionary<string, string> { ["resourceId"] = sourceArm }
        };

        GraphNode data = new()
        {
            NodeId = "ds-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "sql",
            Category = GraphTopologyCategories.Data,
            Properties = new Dictionary<string, string> { ["tf.resource_id"] = targetArm }
        };

        HashSet<string> additionalKeys = new(StringComparer.OrdinalIgnoreCase);
        TopologyProposalRelationshipEndpointIndex.AddGraphNodeEndpointKeys(additionalKeys, compute);
        TopologyProposalRelationshipEndpointIndex.AddGraphNodeEndpointKeys(additionalKeys, data);

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = sourceArm.ToUpperInvariant(),
                TargetId = targetArm.ToUpperInvariant(),
                RelationshipType = RelationshipType.ReadsFrom,
            },
        ];

        List<ManifestRelationship> filtered = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            additionalKeys,
            [],
            [],
            relationships);

        filtered.Should().ContainSingle(relationship =>
            relationship.SourceId == sourceArm.ToUpperInvariant() && relationship.TargetId == targetArm.ToUpperInvariant());
    }

    [Fact]
    public void FilterKnownRelationships_keeps_relationship_when_arm_endpoints_exist_only_in_additional_keys_built_from_mixed_tf_id_and_resourceId_graph_properties()
    {
        const string sourceArm =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";
        const string targetArm =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";

        GraphNode compute = new()
        {
            NodeId = "svc-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "api",
            Category = GraphTopologyCategories.Compute,
            Properties = new Dictionary<string, string> { ["tf.id"] = sourceArm }
        };

        GraphNode data = new()
        {
            NodeId = "ds-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "sql",
            Category = GraphTopologyCategories.Data,
            Properties = new Dictionary<string, string> { ["resourceId"] = targetArm }
        };

        HashSet<string> additionalKeys = new(StringComparer.OrdinalIgnoreCase);
        TopologyProposalRelationshipEndpointIndex.AddGraphNodeEndpointKeys(additionalKeys, compute);
        TopologyProposalRelationshipEndpointIndex.AddGraphNodeEndpointKeys(additionalKeys, data);

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = sourceArm.ToUpperInvariant(),
                TargetId = targetArm.ToUpperInvariant(),
                RelationshipType = RelationshipType.ReadsFrom,
            },
        ];

        List<ManifestRelationship> filtered = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            additionalKeys,
            [],
            [],
            relationships);

        filtered.Should().ContainSingle(relationship =>
            relationship.SourceId == sourceArm.ToUpperInvariant() && relationship.TargetId == targetArm.ToUpperInvariant());
    }

    [Fact]
    public void FilterKnownRelationships_keeps_relationship_when_arm_endpoints_exist_only_in_additional_keys_built_from_mixed_tf_resource_id_and_resourceId_graph_properties()
    {
        const string sourceArm =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";
        const string targetArm =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";

        GraphNode compute = new()
        {
            NodeId = "svc-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "api",
            Category = GraphTopologyCategories.Compute,
            Properties = new Dictionary<string, string> { ["tf.resource_id"] = sourceArm }
        };

        GraphNode data = new()
        {
            NodeId = "ds-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "sql",
            Category = GraphTopologyCategories.Data,
            Properties = new Dictionary<string, string> { ["resourceId"] = targetArm }
        };

        HashSet<string> additionalKeys = new(StringComparer.OrdinalIgnoreCase);
        TopologyProposalRelationshipEndpointIndex.AddGraphNodeEndpointKeys(additionalKeys, compute);
        TopologyProposalRelationshipEndpointIndex.AddGraphNodeEndpointKeys(additionalKeys, data);

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = sourceArm.ToUpperInvariant(),
                TargetId = targetArm.ToUpperInvariant(),
                RelationshipType = RelationshipType.ReadsFrom,
            },
        ];

        List<ManifestRelationship> filtered = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            additionalKeys,
            [],
            [],
            relationships);

        filtered.Should().ContainSingle(relationship =>
            relationship.SourceId == sourceArm.ToUpperInvariant() && relationship.TargetId == targetArm.ToUpperInvariant());
    }

    [Fact]
    public void FilterKnownRelationships_keeps_relationship_when_arm_endpoints_exist_only_in_additional_keys_built_from_mixed_tf_id_and_tf_resource_id_graph_properties()
    {
        const string sourceArm =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";
        const string targetArm =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";

        GraphNode compute = new()
        {
            NodeId = "svc-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "api",
            Category = GraphTopologyCategories.Compute,
            Properties = new Dictionary<string, string> { ["tf.id"] = sourceArm }
        };

        GraphNode data = new()
        {
            NodeId = "ds-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "sql",
            Category = GraphTopologyCategories.Data,
            Properties = new Dictionary<string, string> { ["tf.resource_id"] = targetArm }
        };

        HashSet<string> additionalKeys = new(StringComparer.OrdinalIgnoreCase);
        TopologyProposalRelationshipEndpointIndex.AddGraphNodeEndpointKeys(additionalKeys, compute);
        TopologyProposalRelationshipEndpointIndex.AddGraphNodeEndpointKeys(additionalKeys, data);

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = sourceArm.ToUpperInvariant(),
                TargetId = targetArm.ToUpperInvariant(),
                RelationshipType = RelationshipType.ReadsFrom,
            },
        ];

        List<ManifestRelationship> filtered = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            additionalKeys,
            [],
            [],
            relationships);

        filtered.Should().ContainSingle(relationship =>
            relationship.SourceId == sourceArm.ToUpperInvariant() && relationship.TargetId == targetArm.ToUpperInvariant());
    }

    [Fact]
    public void IsRenameAliasDatastore_returns_false_when_candidate_name_or_id_is_blank()
    {
        List<ManifestDatastore> accepted =
        [
            new ManifestDatastore { DatastoreName = "sql", DatastoreId = "ds-sql" },
        ];

        ManifestDatastore blankName = new() { DatastoreName = "   ", DatastoreId = "ds-sql" };

        TopologyProposalRelationshipEndpointIndex.IsRenameAliasDatastore(blankName, accepted).Should().BeFalse();

        ManifestDatastore blankId = new() { DatastoreName = "orders-db", DatastoreId = "   " };

        TopologyProposalRelationshipEndpointIndex.IsRenameAliasDatastore(blankId, accepted).Should().BeFalse();
    }

    [Fact]
    public void AddDeclaredManifestServiceEndpointAliases_uses_synthetic_node_id_when_service_id_is_blank()
    {
        Dictionary<string, string> aliases = new(StringComparer.OrdinalIgnoreCase);

        ManifestService service = new() { ServiceName = "api", ServiceId = "   " };

        TopologyProposalRelationshipEndpointIndex.AddDeclaredManifestServiceEndpointAliases(aliases, service);

        aliases["api"].Should().Be("svc-api");
        aliases["svc-api"].Should().Be("svc-api");
    }

    [Fact]
    public void AddGraphNodeResolutionKeys_includes_arm_resource_id_resolution_alias()
    {
        const string canonicalArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";
        const string mixedCaseArmId =
            "/subscriptions/SUB/resourceGroups/RG/providers/Microsoft.Web/sites/api-app";

        Dictionary<string, string> endpointKeyToNodeId = new(StringComparer.OrdinalIgnoreCase);

        GraphNode node = new()
        {
            NodeId = "svc-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "api",
            Category = GraphTopologyCategories.Compute,
            Properties = new Dictionary<string, string> { ["resourceId"] = canonicalArmId }
        };

        TopologyProposalRelationshipEndpointIndex.AddGraphNodeResolutionKeys(endpointKeyToNodeId, node);

        endpointKeyToNodeId[mixedCaseArmId].Should().Be("svc-1");
    }

    [Fact]
    public void AddManifestServiceEndpointAliases_leaves_dictionary_empty_when_no_graph_node_matches()
    {
        Dictionary<string, string> aliases = new(StringComparer.OrdinalIgnoreCase);

        ManifestService service = new() { ServiceName = "missing", ServiceId = "svc-missing" };

        TopologyProposalRelationshipEndpointIndex.AddManifestServiceEndpointAliases(aliases, service, []);

        aliases.Should().BeEmpty();
    }

    [Fact]
    public void AddDeclaredManifestDatastoreEndpointAliases_uses_synthetic_node_id_when_datastore_id_is_blank()
    {
        Dictionary<string, string> aliases = new(StringComparer.OrdinalIgnoreCase);

        ManifestDatastore datastore = new() { DatastoreName = "sql", DatastoreId = "   " };

        TopologyProposalRelationshipEndpointIndex.AddDeclaredManifestDatastoreEndpointAliases(aliases, datastore);

        aliases["sql"].Should().Be("ds-sql");
        aliases["ds-sql"].Should().Be("ds-sql");
    }

    [Fact]
    public void AddManifestDatastoreEndpointAliases_leaves_dictionary_empty_when_no_graph_node_matches()
    {
        Dictionary<string, string> aliases = new(StringComparer.OrdinalIgnoreCase);

        ManifestDatastore datastore = new() { DatastoreName = "missing", DatastoreId = "ds-missing" };

        TopologyProposalRelationshipEndpointIndex.AddManifestDatastoreEndpointAliases(aliases, datastore, []);

        aliases.Should().BeEmpty();
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForService_returns_true_when_service_id_matches_graph_node_label()
    {
        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "svc-tf",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "azurerm_linux_web_app.app",
                Category = GraphTopologyCategories.Compute,
                SourceType = "Terraform",
                SourceId = "azurerm_linux_web_app.app",
                Properties = new()
            }
        ];

        ManifestService service = new()
        {
            ServiceName = "app",
            ServiceId = "azurerm_linux_web_app.app"
        };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForService(service, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("svc-tf");
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForService_returns_true_when_service_id_quotes_for_each_key_and_graph_source_id_does_not()
    {
        const string rootAddress = "azurerm_app_service.main";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "svc-primary",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "api",
                Category = GraphTopologyCategories.Compute,
                SourceType = "Terraform",
                SourceId = $"{rootAddress}[primary]",
                Properties = new()
            }
        ];

        ManifestService service = new()
        {
            ServiceName = "renamed-api",
            ServiceId = $"{rootAddress}[\"primary\"]",
        };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForService(service, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("svc-primary");
    }

    [Fact]
    public void EndpointKeyIsKnown_returns_true_when_known_keys_use_unquoted_for_each_and_lookup_uses_quoted_string()
    {
        const string rootAddress = "azurerm_app_service.main";
        HashSet<string> knownKeys = [];

        TopologyProposalRelationshipEndpointIndex.AddManifestServiceEndpointKeys(
            knownKeys,
            new ManifestService
            {
                ServiceName = "api",
                ServiceId = $"{rootAddress}[primary]",
            });

        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown($"{rootAddress}[\"primary\"]", knownKeys)
            .Should()
            .BeTrue();
    }

    [Fact]
    public void DeclaredEndpointKeySetContains_matches_quoted_and_unquoted_terraform_instance_keys()
    {
        const string rootAddress = "azurerm_app_service.main";
        HashSet<string> declaredKeys = [$"{rootAddress}[primary]"];

        TopologyProposalRelationshipEndpointIndex.DeclaredEndpointKeySetContains(
                declaredKeys,
                $"{rootAddress}[\"primary\"]")
            .Should()
            .BeTrue();
    }

    [Fact]
    public void DeclaredEndpointKeySetContains_matches_declared_label_when_endpoint_has_zero_width_format_character()
    {
        const string withZeroWidth = "ap\u200Bi";
        HashSet<string> declaredKeys = [];

        TopologyProposalRelationshipEndpointIndex.AddManifestServiceEndpointKeys(
            declaredKeys,
            new ManifestService { ServiceName = "api", ServiceId = "svc-api" });

        TopologyProposalRelationshipEndpointIndex.DeclaredEndpointKeySetContains(declaredKeys, withZeroWidth)
            .Should()
            .BeTrue();
    }

    [Fact]
    public void ManifestEndpointReferencesEqual_returns_false_when_either_reference_is_null()
    {
        TopologyProposalRelationshipEndpointIndex.ManifestEndpointReferencesEqual(null, "svc-api")
            .Should()
            .BeFalse();
        TopologyProposalRelationshipEndpointIndex.ManifestEndpointReferencesEqual("svc-api", null)
            .Should()
            .BeFalse();
        TopologyProposalRelationshipEndpointIndex.ManifestEndpointReferencesEqual(null, null)
            .Should()
            .BeFalse();
    }

    [Fact]
    public void ManifestEndpointReferencesEqual_matches_references_that_differ_only_by_zero_width_format_character()
    {
        TopologyProposalRelationshipEndpointIndex.ManifestEndpointReferencesEqual("api", "ap\u200Bi")
            .Should()
            .BeTrue();
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForService_returns_true_when_node_label_has_zero_width_format_character()
    {
        const string serviceId = "svc-api";
        ManifestService service = new() { ServiceId = serviceId, ServiceName = "api" };

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "svc-primary",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "ap\u200Bi",
                Category = GraphTopologyCategories.Compute,
                SourceId = "ProposedChanges",
            },
        ];

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForService(service, graphNodes, out string nodeId)
            .Should()
            .BeTrue();
        nodeId.Should().Be("svc-primary");
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForDatastore_returns_true_when_datastore_id_quotes_for_each_key_and_graph_source_id_does_not()
    {
        const string rootAddress = "azurerm_storage_account.main";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "ds-primary",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "storage",
                Category = GraphTopologyCategories.Storage,
                SourceType = "Terraform",
                SourceId = $"{rootAddress}[primary]",
                Properties = new()
            }
        ];

        ManifestDatastore datastore = new()
        {
            DatastoreName = "renamed-storage",
            DatastoreId = $"{rootAddress}[\"primary\"]",
        };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForDatastore(datastore, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("ds-primary");
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForDatastore_returns_true_when_datastore_id_matches_graph_node_label()
    {
        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "ds-tf",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "azurerm_mssql_server.main",
                Category = GraphTopologyCategories.Data,
                SourceType = "Terraform",
                SourceId = "azurerm_mssql_server.main",
                Properties = new()
            }
        ];

        ManifestDatastore datastore = new()
        {
            DatastoreName = "sql",
            DatastoreId = "azurerm_mssql_server.main"
        };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForDatastore(datastore, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("ds-tf");
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForService_returns_false_when_graph_node_is_not_topology_resource()
    {
        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "req-1",
                NodeType = GraphNodeTypes.Requirement,
                Label = "api",
                Properties = new()
            }
        ];

        ManifestService service = new() { ServiceName = "api", ServiceId = "svc-api" };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForService(service, graphNodes, out string nodeId)
            .Should()
            .BeFalse();

        nodeId.Should().BeEmpty();
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForService_returns_true_when_service_id_is_datastore_synthetic_for_node_label()
    {
        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "svc-1",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "api",
                Category = GraphTopologyCategories.Compute,
                Properties = new()
            }
        ];

        ManifestService service = new() { ServiceName = "overlay", ServiceId = "ds-api" };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForService(service, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("svc-1");
    }

    [Fact]
    public void RelationshipEndpointsAreKnown_trims_surrounding_whitespace_on_endpoint_ids()
    {
        HashSet<string> knownEndpointKeys = new(StringComparer.OrdinalIgnoreCase)
        {
            "svc-api",
            "ds-sql",
        };

        ManifestRelationship relationship = new()
        {
            SourceId = "  svc-api  ",
            TargetId = "  ds-sql  ",
            RelationshipType = RelationshipType.ReadsFrom,
        };

        TopologyProposalRelationshipEndpointIndex.RelationshipEndpointsAreKnown(relationship, knownEndpointKeys)
            .Should()
            .BeTrue();
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForDatastore_returns_true_when_datastore_id_is_service_synthetic_for_node_label()
    {
        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "ds-1",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "sql",
                Category = GraphTopologyCategories.Data,
                Properties = new()
            }
        ];

        ManifestDatastore datastore = new() { DatastoreName = "overlay", DatastoreId = "svc-sql" };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForDatastore(datastore, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("ds-1");
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForDatastore_returns_false_when_graph_node_is_not_topology_resource()
    {
        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "req-1",
                NodeType = GraphNodeTypes.Requirement,
                Label = "sql",
                Properties = new()
            }
        ];

        ManifestDatastore datastore = new() { DatastoreName = "sql", DatastoreId = "ds-sql" };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForDatastore(datastore, graphNodes, out string nodeId)
            .Should()
            .BeFalse();

        nodeId.Should().BeEmpty();
    }

    [Fact]
    public void AddGraphNodeResolutionKeys_maps_requirement_node_label_and_id()
    {
        Dictionary<string, string> endpointKeyToNodeId = new(StringComparer.OrdinalIgnoreCase);
        GraphNode node = new()
        {
            NodeId = "req-1",
            NodeType = GraphNodeTypes.Requirement,
            Label = "api",
            Properties = new()
        };

        TopologyProposalRelationshipEndpointIndex.AddGraphNodeResolutionKeys(endpointKeyToNodeId, node);

        endpointKeyToNodeId.Should().ContainKey("req-1").WhoseValue.Should().Be("req-1");
        endpointKeyToNodeId.Should().ContainKey("api").WhoseValue.Should().Be("req-1");
    }

    [Fact]
    public void AddGraphNodeEndpointKeys_registers_requirement_node_label_and_id()
    {
        HashSet<string> knownEndpointKeys = new(StringComparer.OrdinalIgnoreCase);
        GraphNode node = new()
        {
            NodeId = "req-1",
            NodeType = GraphNodeTypes.Requirement,
            Label = "api",
            Properties = new()
        };

        TopologyProposalRelationshipEndpointIndex.AddGraphNodeEndpointKeys(knownEndpointKeys, node);

        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown("req-1", knownEndpointKeys).Should().BeTrue();
        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown("api", knownEndpointKeys).Should().BeTrue();
    }

    [Fact]
    public void AddGraphNodeEndpointKeys_indexes_node_id_when_label_is_empty()
    {
        HashSet<string> knownEndpointKeys = new(StringComparer.OrdinalIgnoreCase);
        GraphNode node = new()
        {
            NodeId = "svc-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = string.Empty,
            Category = GraphTopologyCategories.Compute,
            Properties = new()
        };

        TopologyProposalRelationshipEndpointIndex.AddGraphNodeEndpointKeys(knownEndpointKeys, node);

        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown("svc-1", knownEndpointKeys).Should().BeTrue();
        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown("svc-", knownEndpointKeys).Should().BeFalse();
    }

    [Fact]
    public void AddGraphNodeResolutionKeys_maps_node_id_when_label_is_empty()
    {
        Dictionary<string, string> endpointKeyToNodeId = new(StringComparer.OrdinalIgnoreCase);
        GraphNode node = new()
        {
            NodeId = "svc-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = string.Empty,
            Category = GraphTopologyCategories.Compute,
            Properties = new()
        };

        TopologyProposalRelationshipEndpointIndex.AddGraphNodeResolutionKeys(endpointKeyToNodeId, node);

        endpointKeyToNodeId.Should().ContainKey("svc-1").WhoseValue.Should().Be("svc-1");
        endpointKeyToNodeId.Should().NotContainKey(string.Empty);
        endpointKeyToNodeId.Should().NotContainKey("svc-");
    }

    [Fact]
    public void AddGraphNodeEndpointKeys_indexes_node_id_as_known_endpoint()
    {
        HashSet<string> knownEndpointKeys = new(StringComparer.OrdinalIgnoreCase);

        GraphNode node = new()
        {
            NodeId = "svc-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "api",
            Category = GraphTopologyCategories.Compute,
            Properties = new()
        };

        TopologyProposalRelationshipEndpointIndex.AddGraphNodeEndpointKeys(knownEndpointKeys, node);

        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown("svc-1", knownEndpointKeys).Should().BeTrue();
        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown("api", knownEndpointKeys).Should().BeTrue();
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForService_returns_true_when_service_id_matches_graph_node_source_id()
    {
        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "svc-1",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "api",
                Category = GraphTopologyCategories.Compute,
                SourceId = "azurerm_linux_web_app.app",
                Properties = new()
            }
        ];

        ManifestService service = new() { ServiceName = "app", ServiceId = "azurerm_linux_web_app.app" };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForService(service, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("svc-1");
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForService_returns_true_when_service_id_matches_arm_resource_id_on_node()
    {
        const string canonicalArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";
        const string mixedCaseArmId =
            "/subscriptions/SUB/resourceGroups/RG/providers/Microsoft.Web/sites/api-app";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "svc-1",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "api",
                Category = GraphTopologyCategories.Compute,
                Properties = new Dictionary<string, string> { ["resourceId"] = canonicalArmId }
            }
        ];

        ManifestService service = new() { ServiceName = "app", ServiceId = mixedCaseArmId };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForService(service, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("svc-1");
    }

    [Fact]
    public void AddGraphNodeResolutionKeys_maps_node_id_and_label_to_node_id()
    {
        Dictionary<string, string> endpointKeyToNodeId = new(StringComparer.OrdinalIgnoreCase);

        GraphNode node = new()
        {
            NodeId = "svc-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "api",
            Category = GraphTopologyCategories.Compute,
            Properties = new()
        };

        TopologyProposalRelationshipEndpointIndex.AddGraphNodeResolutionKeys(endpointKeyToNodeId, node);

        endpointKeyToNodeId["svc-1"].Should().Be("svc-1");
        endpointKeyToNodeId["api"].Should().Be("svc-1");
    }

    [Fact]
    public void FilterKnownRelationships_matches_relationship_endpoints_case_insensitively()
    {
        List<ManifestService> services =
        [
            new ManifestService { ServiceName = "api", ServiceId = "svc-api" },
        ];

        List<ManifestDatastore> datastores =
        [
            new ManifestDatastore { DatastoreName = "sql", DatastoreId = "ds-sql" },
        ];

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = "SVC-API",
                TargetId = "DS-SQL",
                RelationshipType = RelationshipType.ReadsFrom,
            },
        ];

        List<ManifestRelationship> filtered = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            services,
            datastores,
            relationships);

        filtered.Should().ContainSingle();
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForDatastore_returns_true_when_datastore_id_matches_graph_node_source_id()
    {
        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "ds-1",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "sql",
                Category = GraphTopologyCategories.Data,
                SourceId = "azurerm_mssql_database.orders",
                Properties = new()
            }
        ];

        ManifestDatastore datastore = new()
        {
            DatastoreName = "orders",
            DatastoreId = "azurerm_mssql_database.orders"
        };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForDatastore(datastore, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("ds-1");
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForDatastore_returns_true_when_datastore_id_matches_arm_resource_id_on_node()
    {
        const string canonicalArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";
        const string mixedCaseArmId =
            "/subscriptions/SUB/resourceGroups/RG/providers/Microsoft.Sql/servers/sql-srv";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "ds-1",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "sql",
                Category = GraphTopologyCategories.Data,
                Properties = new Dictionary<string, string> { ["resourceId"] = canonicalArmId }
            }
        ];

        ManifestDatastore datastore = new() { DatastoreName = "sql", DatastoreId = mixedCaseArmId };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForDatastore(datastore, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("ds-1");
    }

    [Fact]
    public void TryClaimService_registers_arm_resource_id_variants_in_claimed_endpoint_keys()
    {
        const string canonicalArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";
        const string mixedCaseArmId =
            "/subscriptions/SUB/resourceGroups/RG/providers/Microsoft.Web/sites/api-app";

        HashSet<string> claimed = new(StringComparer.OrdinalIgnoreCase);

        ManifestService first = new() { ServiceName = "api", ServiceId = mixedCaseArmId };

        TopologyProposalRelationshipEndpointIndex.TryClaimService(first, claimed).Should().BeTrue();
        claimed.Should().Contain(canonicalArmId);

        ManifestService duplicate = new() { ServiceName = "other", ServiceId = canonicalArmId };

        TopologyProposalRelationshipEndpointIndex.TryClaimService(duplicate, claimed).Should().BeFalse();
    }

    [Fact]
    public void TryClaimDatastore_registers_arm_resource_id_variants_in_claimed_endpoint_keys()
    {
        const string canonicalArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";
        const string mixedCaseArmId =
            "/subscriptions/SUB/resourceGroups/RG/providers/Microsoft.Sql/servers/sql-srv";

        HashSet<string> claimed = new(StringComparer.OrdinalIgnoreCase);

        ManifestDatastore first = new() { DatastoreName = "sql", DatastoreId = mixedCaseArmId };

        TopologyProposalRelationshipEndpointIndex.TryClaimDatastore(first, claimed).Should().BeTrue();
        claimed.Should().Contain(canonicalArmId);

        ManifestDatastore duplicate = new() { DatastoreName = "other", DatastoreId = canonicalArmId };

        TopologyProposalRelationshipEndpointIndex.TryClaimDatastore(duplicate, claimed).Should().BeFalse();
    }

    [Fact]
    public void AddGraphNodeEndpointKeys_indexes_non_sentinel_source_id_as_known_endpoint()
    {
        HashSet<string> knownEndpointKeys = new(StringComparer.OrdinalIgnoreCase);

        GraphNode node = new()
        {
            NodeId = "svc-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "api",
            Category = GraphTopologyCategories.Compute,
            SourceId = "azurerm_linux_web_app.app",
            Properties = new()
        };

        TopologyProposalRelationshipEndpointIndex.AddGraphNodeEndpointKeys(knownEndpointKeys, node);

        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown("azurerm_linux_web_app.app", knownEndpointKeys)
            .Should()
            .BeTrue();
    }

    [Fact]
    public void AddGraphNodeResolutionKeys_maps_source_id_to_node_id_when_not_proposed_changes_sentinel()
    {
        Dictionary<string, string> endpointKeyToNodeId = new(StringComparer.OrdinalIgnoreCase);

        GraphNode node = new()
        {
            NodeId = "svc-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "api",
            Category = GraphTopologyCategories.Compute,
            SourceId = "azurerm_linux_web_app.app",
            Properties = new()
        };

        TopologyProposalRelationshipEndpointIndex.AddGraphNodeResolutionKeys(endpointKeyToNodeId, node);

        endpointKeyToNodeId["azurerm_linux_web_app.app"].Should().Be("svc-1");
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForDatastore_returns_true_when_datastore_name_matches_synthetic_node_id()
    {
        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "ds-sql",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "sql",
                Category = GraphTopologyCategories.Data,
                Properties = new()
            }
        ];

        ManifestDatastore datastore = new() { DatastoreName = "sql", DatastoreId = "ds-proposed" };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForDatastore(datastore, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("ds-sql");
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForService_returns_true_when_service_name_matches_synthetic_node_id()
    {
        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "svc-api",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "billing-api",
                Category = GraphTopologyCategories.Compute,
                Properties = new()
            }
        ];

        ManifestService service = new() { ServiceName = "api", ServiceId = "svc-proposed" };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForService(service, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("svc-api");
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForService_returns_true_when_service_id_matches_node_id()
    {
        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "svc-inventoried",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "api",
                Category = GraphTopologyCategories.Compute,
                Properties = new()
            }
        ];

        ManifestService service = new() { ServiceName = "other", ServiceId = "svc-inventoried" };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForService(service, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("svc-inventoried");
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForDatastore_returns_true_when_datastore_id_matches_node_id()
    {
        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "ds-inventoried",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "sql",
                Category = GraphTopologyCategories.Data,
                Properties = new()
            }
        ];

        ManifestDatastore datastore = new() { DatastoreName = "other", DatastoreId = "ds-inventoried" };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForDatastore(datastore, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("ds-inventoried");
    }

    [Fact]
    public void AddDeclaredManifestDatastoreEndpointAliases_registers_arm_id_resolution_aliases()
    {
        const string canonicalArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";
        const string mixedCaseArmId =
            "/subscriptions/SUB/resourceGroups/RG/providers/Microsoft.Sql/servers/sql-srv";

        Dictionary<string, string> aliases = new(StringComparer.OrdinalIgnoreCase);

        ManifestDatastore datastore = new() { DatastoreName = "sql", DatastoreId = mixedCaseArmId };

        TopologyProposalRelationshipEndpointIndex.AddDeclaredManifestDatastoreEndpointAliases(aliases, datastore);

        aliases[mixedCaseArmId].Should().Be(mixedCaseArmId);
        aliases[canonicalArmId].Should().Be(mixedCaseArmId);
    }

    [Fact]
    public void AddDeclaredManifestServiceEndpointAliases_registers_arm_id_resolution_aliases()
    {
        const string canonicalArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";
        const string mixedCaseArmId =
            "/subscriptions/SUB/resourceGroups/RG/providers/Microsoft.Web/sites/api-app";

        Dictionary<string, string> aliases = new(StringComparer.OrdinalIgnoreCase);

        ManifestService service = new() { ServiceName = "api", ServiceId = mixedCaseArmId };

        TopologyProposalRelationshipEndpointIndex.AddDeclaredManifestServiceEndpointAliases(aliases, service);

        aliases[mixedCaseArmId].Should().Be(mixedCaseArmId);
        aliases[canonicalArmId].Should().Be(mixedCaseArmId);
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForService_returns_true_when_service_name_matches_graph_node_label()
    {
        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "svc-1",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "api",
                Category = GraphTopologyCategories.Compute,
                Properties = new()
            }
        ];

        ManifestService service = new() { ServiceName = "api", ServiceId = "svc-proposed" };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForService(service, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("svc-1");
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForDatastore_returns_true_when_datastore_name_matches_graph_node_label()
    {
        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "ds-1",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "sql",
                Category = GraphTopologyCategories.Data,
                Properties = new()
            }
        ];

        ManifestDatastore datastore = new() { DatastoreName = "sql", DatastoreId = "ds-proposed" };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForDatastore(datastore, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("ds-1");
    }

    [Fact]
    public void FilterKnownRelationships_keeps_multiple_known_relationships()
    {
        List<ManifestService> services =
        [
            new ManifestService { ServiceName = "api", ServiceId = "svc-api" },
            new ManifestService { ServiceName = "worker", ServiceId = "svc-worker" },
        ];

        List<ManifestDatastore> datastores =
        [
            new ManifestDatastore { DatastoreName = "sql", DatastoreId = "ds-sql" },
        ];

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = "svc-api",
                TargetId = "ds-sql",
                RelationshipType = RelationshipType.ReadsFrom,
            },
            new ManifestRelationship
            {
                SourceId = "svc-worker",
                TargetId = "ds-sql",
                RelationshipType = RelationshipType.WritesTo,
            },
        ];

        List<ManifestRelationship> filtered = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            services,
            datastores,
            relationships);

        filtered.Should().HaveCount(2);
    }

    [Fact]
    public void AddGraphNodeEndpointKeys_indexes_both_synthetic_prefixes_when_category_is_unset()
    {
        HashSet<string> knownEndpointKeys = new(StringComparer.OrdinalIgnoreCase);

        GraphNode node = new()
        {
            NodeId = "node-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "shared",
            Category = null,
            Properties = new()
        };

        TopologyProposalRelationshipEndpointIndex.AddGraphNodeEndpointKeys(knownEndpointKeys, node);

        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown("svc-shared", knownEndpointKeys).Should().BeTrue();
        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown("ds-shared", knownEndpointKeys).Should().BeTrue();
    }

    [Fact]
    public void AddGraphNodeResolutionKeys_keeps_first_node_id_when_label_alias_already_registered()
    {
        Dictionary<string, string> endpointKeyToNodeId = new(StringComparer.OrdinalIgnoreCase);

        GraphNode first = new()
        {
            NodeId = "svc-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "api",
            Category = GraphTopologyCategories.Compute,
            Properties = new()
        };

        GraphNode second = new()
        {
            NodeId = "svc-2",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "api",
            Category = GraphTopologyCategories.Compute,
            Properties = new()
        };

        TopologyProposalRelationshipEndpointIndex.AddGraphNodeResolutionKeys(endpointKeyToNodeId, first);
        TopologyProposalRelationshipEndpointIndex.AddGraphNodeResolutionKeys(endpointKeyToNodeId, second);

        endpointKeyToNodeId["api"].Should().Be("svc-1");
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForService_returns_true_when_service_name_matches_arm_resource_id_on_node()
    {
        const string canonicalArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";
        const string mixedCaseArmId =
            "/subscriptions/SUB/resourceGroups/RG/providers/Microsoft.Web/sites/api-app";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "svc-1",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "api",
                Category = GraphTopologyCategories.Compute,
                Properties = new Dictionary<string, string> { ["resourceId"] = canonicalArmId }
            }
        ];

        ManifestService service = new() { ServiceName = mixedCaseArmId, ServiceId = "svc-proposed" };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForService(service, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("svc-1");
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForService_returns_true_when_service_name_matches_arm_tf_id_property_on_node()
    {
        const string canonicalArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";
        const string mixedCaseArmId =
            "/subscriptions/SUB/resourceGroups/RG/providers/Microsoft.Web/sites/api-app";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "svc-1",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "api",
                Category = GraphTopologyCategories.Compute,
                Properties = new Dictionary<string, string> { ["tf.id"] = canonicalArmId }
            }
        ];

        ManifestService service = new() { ServiceName = mixedCaseArmId, ServiceId = "svc-proposed" };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForService(service, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("svc-1");
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForService_returns_true_when_service_id_matches_arm_tf_id_property_on_node()
    {
        const string canonicalArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";
        const string mixedCaseArmId =
            "/subscriptions/SUB/resourceGroups/RG/providers/Microsoft.Web/sites/api-app";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "svc-1",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "api",
                Category = GraphTopologyCategories.Compute,
                Properties = new Dictionary<string, string> { ["tf.id"] = canonicalArmId }
            }
        ];

        ManifestService service = new() { ServiceName = "api", ServiceId = mixedCaseArmId };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForService(service, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("svc-1");
    }

    [Fact]
    public void FilterKnownRelationships_keeps_only_known_rows_when_list_mixes_valid_and_invalid_relationships()
    {
        List<ManifestService> services =
        [
            new ManifestService { ServiceName = "api", ServiceId = "svc-api" },
        ];

        List<ManifestDatastore> datastores =
        [
            new ManifestDatastore { DatastoreName = "sql", DatastoreId = "ds-sql" },
        ];

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = "svc-api",
                TargetId = "ds-sql",
                RelationshipType = RelationshipType.ReadsFrom,
            },
            new ManifestRelationship
            {
                SourceId = "svc-api",
                TargetId = "ds-missing",
                RelationshipType = RelationshipType.ReadsFrom,
            },
        ];

        List<ManifestRelationship> filtered = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            services,
            datastores,
            relationships);

        filtered.Should().ContainSingle(r => r.TargetId == "ds-sql");
    }

    [Fact]
    public void AddGraphNodeEndpointKeys_indexes_ds_synthetic_when_compute_node_has_terraform_datastore_source_id()
    {
        HashSet<string> knownEndpointKeys = new(StringComparer.OrdinalIgnoreCase);

        GraphNode node = new()
        {
            NodeId = "svc-orders",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "orders",
            Category = GraphTopologyCategories.Compute,
            SourceId = "azurerm_mssql_database.orders",
            Properties = new()
        };

        TopologyProposalRelationshipEndpointIndex.AddGraphNodeEndpointKeys(knownEndpointKeys, node);

        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown("ds-orders", knownEndpointKeys).Should().BeTrue();
    }

    [Fact]
    public void AddGraphNodeEndpointKeys_indexes_svc_synthetic_when_data_node_has_terraform_service_source_id()
    {
        HashSet<string> knownEndpointKeys = new(StringComparer.OrdinalIgnoreCase);

        GraphNode node = new()
        {
            NodeId = "ds-app",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "app",
            Category = GraphTopologyCategories.Data,
            SourceId = "azurerm_linux_web_app.app",
            Properties = new()
        };

        TopologyProposalRelationshipEndpointIndex.AddGraphNodeEndpointKeys(knownEndpointKeys, node);

        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown("svc-app", knownEndpointKeys).Should().BeTrue();
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForDatastore_returns_true_when_datastore_name_matches_arm_resource_id_on_node()
    {
        const string canonicalArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";
        const string mixedCaseArmId =
            "/subscriptions/SUB/resourceGroups/RG/providers/Microsoft.Sql/servers/sql-srv";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "ds-1",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "sql",
                Category = GraphTopologyCategories.Data,
                Properties = new Dictionary<string, string> { ["resourceId"] = canonicalArmId }
            }
        ];

        ManifestDatastore datastore = new() { DatastoreName = mixedCaseArmId, DatastoreId = "ds-proposed" };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForDatastore(datastore, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("ds-1");
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForDatastore_returns_true_when_datastore_name_matches_arm_tf_id_property_on_node()
    {
        const string canonicalArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";
        const string mixedCaseArmId =
            "/subscriptions/SUB/resourceGroups/RG/providers/Microsoft.Sql/servers/sql-srv";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "ds-1",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "sql",
                Category = GraphTopologyCategories.Data,
                Properties = new Dictionary<string, string> { ["tf.id"] = canonicalArmId }
            }
        ];

        ManifestDatastore datastore = new() { DatastoreName = mixedCaseArmId, DatastoreId = "ds-proposed" };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForDatastore(datastore, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("ds-1");
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForDatastore_returns_true_when_datastore_id_matches_arm_tf_id_property_on_node()
    {
        const string canonicalArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";
        const string mixedCaseArmId =
            "/subscriptions/SUB/resourceGroups/RG/providers/Microsoft.Sql/servers/sql-srv";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "ds-1",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "sql",
                Category = GraphTopologyCategories.Data,
                Properties = new Dictionary<string, string> { ["tf.id"] = canonicalArmId }
            }
        ];

        ManifestDatastore datastore = new() { DatastoreName = "sql", DatastoreId = mixedCaseArmId };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForDatastore(datastore, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("ds-1");
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForService_returns_true_when_service_name_matches_arm_tf_resource_id_property_on_node()
    {
        const string canonicalArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";
        const string mixedCaseArmId =
            "/subscriptions/SUB/resourceGroups/RG/providers/Microsoft.Web/sites/api-app";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "svc-1",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "api",
                Category = GraphTopologyCategories.Compute,
                Properties = new Dictionary<string, string> { ["tf.resource_id"] = canonicalArmId }
            }
        ];

        ManifestService service = new() { ServiceName = mixedCaseArmId, ServiceId = "svc-proposed" };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForService(service, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("svc-1");
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForService_returns_true_when_service_id_matches_arm_tf_resource_id_property_on_node()
    {
        const string canonicalArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";
        const string mixedCaseArmId =
            "/subscriptions/SUB/resourceGroups/RG/providers/Microsoft.Web/sites/api-app";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "svc-1",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "api",
                Category = GraphTopologyCategories.Compute,
                Properties = new Dictionary<string, string> { ["tf.resource_id"] = canonicalArmId }
            }
        ];

        ManifestService service = new() { ServiceName = "api", ServiceId = mixedCaseArmId };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForService(service, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("svc-1");
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForDatastore_returns_true_when_datastore_name_matches_arm_tf_resource_id_property_on_node()
    {
        const string canonicalArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";
        const string mixedCaseArmId =
            "/subscriptions/SUB/resourceGroups/RG/providers/Microsoft.Sql/servers/sql-srv";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "ds-1",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "sql",
                Category = GraphTopologyCategories.Data,
                Properties = new Dictionary<string, string> { ["tf.resource_id"] = canonicalArmId }
            }
        ];

        ManifestDatastore datastore = new() { DatastoreName = mixedCaseArmId, DatastoreId = "ds-proposed" };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForDatastore(datastore, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("ds-1");
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForDatastore_returns_true_when_datastore_id_matches_arm_tf_resource_id_property_on_node()
    {
        const string canonicalArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";
        const string mixedCaseArmId =
            "/subscriptions/SUB/resourceGroups/RG/providers/Microsoft.Sql/servers/sql-srv";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "ds-1",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "sql",
                Category = GraphTopologyCategories.Data,
                Properties = new Dictionary<string, string> { ["tf.resource_id"] = canonicalArmId }
            }
        ];

        ManifestDatastore datastore = new() { DatastoreName = "sql", DatastoreId = mixedCaseArmId };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForDatastore(datastore, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("ds-1");
    }

    [Fact]
    public void EndpointKeyIsKnown_returns_false_for_unrelated_literal_endpoint_key()
    {
        HashSet<string> knownEndpointKeys = new(StringComparer.OrdinalIgnoreCase) { "svc-api", "ds-sql" };

        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown("not-indexed", knownEndpointKeys).Should().BeFalse();
    }

    [Fact]
    public void AddGraphNodeResolutionKeys_maps_both_synthetic_aliases_when_category_is_unset()
    {
        Dictionary<string, string> endpointKeyToNodeId = new(StringComparer.OrdinalIgnoreCase);
        GraphNode node = new()
        {
            NodeId = "node-shared",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "shared",
            Category = null,
            Properties = new()
        };

        TopologyProposalRelationshipEndpointIndex.AddGraphNodeResolutionKeys(endpointKeyToNodeId, node);

        endpointKeyToNodeId.Should().ContainKey("svc-shared").WhoseValue.Should().Be("node-shared");
        endpointKeyToNodeId.Should().ContainKey("ds-shared").WhoseValue.Should().Be("node-shared");
    }

    [Fact]
    public void AddGraphNodeResolutionKeys_maps_ds_synthetic_alias_for_storage_category_node()
    {
        Dictionary<string, string> endpointKeyToNodeId = new(StringComparer.OrdinalIgnoreCase);
        GraphNode node = new()
        {
            NodeId = "ds-blob",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "blob",
            Category = GraphTopologyCategories.Storage,
            Properties = new()
        };

        TopologyProposalRelationshipEndpointIndex.AddGraphNodeResolutionKeys(endpointKeyToNodeId, node);

        endpointKeyToNodeId.Should().ContainKey("ds-blob").WhoseValue.Should().Be("ds-blob");
        endpointKeyToNodeId.Should().NotContainKey("svc-blob");
    }

    [Fact]
    public void EndpointKeyIsKnown_accepts_mixed_case_synthetic_prefix_when_canonical_key_indexed()
    {
        HashSet<string> knownEndpointKeys = new(StringComparer.OrdinalIgnoreCase);
        GraphNode node = new()
        {
            NodeId = "svc-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "api",
            Category = GraphTopologyCategories.Compute,
            Properties = new()
        };

        TopologyProposalRelationshipEndpointIndex.AddGraphNodeEndpointKeys(knownEndpointKeys, node);

        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown("SVC-api", knownEndpointKeys).Should().BeTrue();
    }

    [Fact]
    public void AddGraphNodeEndpointKeys_indexes_ds_synthetic_for_storage_category_node()
    {
        HashSet<string> knownEndpointKeys = new(StringComparer.OrdinalIgnoreCase);
        GraphNode node = new()
        {
            NodeId = "ds-blob",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "blob",
            Category = GraphTopologyCategories.Storage,
            Properties = new()
        };

        TopologyProposalRelationshipEndpointIndex.AddGraphNodeEndpointKeys(knownEndpointKeys, node);

        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown("ds-blob", knownEndpointKeys).Should().BeTrue();
        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown("svc-blob", knownEndpointKeys).Should().BeFalse();
    }

    [Fact]
    public void AddGraphNodeResolutionKeys_does_not_map_cross_category_synthetic_aliases_used_only_by_edge_mapper()
    {
        Dictionary<string, string> computeResolution = new(StringComparer.OrdinalIgnoreCase);
        GraphNode computeWithDatastoreTf = new()
        {
            NodeId = "svc-orders",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "orders",
            Category = GraphTopologyCategories.Compute,
            SourceId = "azurerm_mssql_database.orders",
            Properties = new()
        };

        TopologyProposalRelationshipEndpointIndex.AddGraphNodeResolutionKeys(computeResolution, computeWithDatastoreTf);

        computeResolution.Should().ContainKey("svc-orders");
        computeResolution.Should().NotContainKey("ds-orders");

        Dictionary<string, string> dataResolution = new(StringComparer.OrdinalIgnoreCase);
        GraphNode dataWithServiceTf = new()
        {
            NodeId = "ds-app",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "app",
            Category = GraphTopologyCategories.Data,
            SourceId = "azurerm_linux_web_app.app",
            Properties = new()
        };

        TopologyProposalRelationshipEndpointIndex.AddGraphNodeResolutionKeys(dataResolution, dataWithServiceTf);

        dataResolution.Should().ContainKey("ds-app");
        dataResolution.Should().NotContainKey("svc-app");
    }

    [Fact]
    public void AddGraphNodeEndpointKeys_indexes_primary_and_cross_category_synthetic_keys_on_misclassified_nodes()
    {
        HashSet<string> computeKeys = new(StringComparer.OrdinalIgnoreCase);
        GraphNode computeWithDatastoreTf = new()
        {
            NodeId = "svc-orders",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "orders",
            Category = GraphTopologyCategories.Compute,
            SourceId = "azurerm_mssql_database.orders",
            Properties = new()
        };

        TopologyProposalRelationshipEndpointIndex.AddGraphNodeEndpointKeys(computeKeys, computeWithDatastoreTf);

        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown("svc-orders", computeKeys).Should().BeTrue();
        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown("ds-orders", computeKeys).Should().BeTrue();

        HashSet<string> dataKeys = new(StringComparer.OrdinalIgnoreCase);
        GraphNode dataWithServiceTf = new()
        {
            NodeId = "ds-app",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "app",
            Category = GraphTopologyCategories.Data,
            SourceId = "azurerm_linux_web_app.app",
            Properties = new()
        };

        TopologyProposalRelationshipEndpointIndex.AddGraphNodeEndpointKeys(dataKeys, dataWithServiceTf);

        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown("ds-app", dataKeys).Should().BeTrue();
        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown("svc-app", dataKeys).Should().BeTrue();
    }

    [Fact]
    public void AddManifestServiceEndpointKeys_does_not_register_keys_when_name_and_id_are_whitespace()
    {
        HashSet<string> endpointKeys = new(StringComparer.OrdinalIgnoreCase);

        ManifestService service = new() { ServiceName = "   ", ServiceId = "   " };

        TopologyProposalRelationshipEndpointIndex.AddManifestServiceEndpointKeys(endpointKeys, service);

        endpointKeys.Should().BeEmpty();
    }

    [Fact]
    public void AddManifestDatastoreEndpointKeys_does_not_register_keys_when_name_and_id_are_whitespace()
    {
        HashSet<string> endpointKeys = new(StringComparer.OrdinalIgnoreCase);

        ManifestDatastore datastore = new() { DatastoreName = "   ", DatastoreId = "   " };

        TopologyProposalRelationshipEndpointIndex.AddManifestDatastoreEndpointKeys(endpointKeys, datastore);

        endpointKeys.Should().BeEmpty();
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForService_returns_true_when_graph_node_is_agent_proposed_topology_resource()
    {
        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "svc-worker",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "worker",
                Category = GraphTopologyCategories.Compute,
                SourceType = nameof(AgentType.Topology),
                SourceId = "ProposedChanges",
                Properties = new()
            }
        ];

        ManifestService service = new() { ServiceName = "worker", ServiceId = "svc-worker" };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForService(service, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("svc-worker");
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForDatastore_returns_true_when_graph_node_is_agent_proposed_topology_resource()
    {
        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "ds-ledger",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "ledger",
                Category = GraphTopologyCategories.Data,
                SourceType = nameof(AgentType.Topology),
                SourceId = "ProposedChanges",
                Properties = new()
            }
        ];

        ManifestDatastore datastore = new() { DatastoreName = "ledger", DatastoreId = "ds-ledger" };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForDatastore(datastore, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("ds-ledger");
    }

    [Fact]
    public void FilterKnownRelationships_accepts_relationship_when_additional_endpoint_keys_are_empty()
    {
        List<ManifestService> services =
        [
            new ManifestService { ServiceName = "api", ServiceId = "svc-api" },
        ];

        List<ManifestDatastore> datastores =
        [
            new ManifestDatastore { DatastoreName = "sql", DatastoreId = "ds-sql" },
        ];

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = "api",
                TargetId = "sql",
                RelationshipType = RelationshipType.ReadsFrom
            }
        ];

        List<ManifestRelationship> filtered = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            [],
            services,
            datastores,
            relationships);

        filtered.Should().ContainSingle();
    }

    [Fact]
    public void EndpointKeyIsKnown_matches_synthetic_key_when_known_set_uses_different_casing()
    {
        HashSet<string> knownEndpointKeys = new(StringComparer.OrdinalIgnoreCase) { "svc-api" };

        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown("SVC-api", knownEndpointKeys).Should().BeTrue();
        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown("DS-sql", new(StringComparer.OrdinalIgnoreCase) { "ds-sql" })
            .Should()
            .BeTrue();
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForService_returns_true_when_service_id_matches_ds_synthetic_for_compute_node_label()
    {
        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "svc-api",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "api",
                Category = GraphTopologyCategories.Compute,
                SourceType = "Terraform",
                SourceId = "azurerm_app_service.main",
                Properties = new()
            }
        ];

        ManifestService service = new() { ServiceName = "other", ServiceId = "ds-api" };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForService(service, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("svc-api");
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForDatastore_returns_true_when_datastore_id_matches_svc_synthetic_for_data_node_label()
    {
        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "ds-sql",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "sql",
                Category = GraphTopologyCategories.Data,
                SourceType = "Terraform",
                SourceId = "azurerm_mssql_server.main",
                Properties = new()
            }
        ];

        ManifestDatastore datastore = new() { DatastoreName = "other", DatastoreId = "svc-sql" };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForDatastore(datastore, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("ds-sql");
    }

    [Fact]
    public void FilterKnownRelationships_accepts_relationship_when_additional_endpoint_keys_supply_missing_target()
    {
        List<ManifestService> services =
        [
            new ManifestService { ServiceName = "api", ServiceId = "svc-api" },
        ];

        List<ManifestDatastore> datastores = [];

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = "api",
                TargetId = "external-sql",
                RelationshipType = RelationshipType.ReadsFrom
            }
        ];

        List<ManifestRelationship> filtered = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            ["external-sql"],
            services,
            datastores,
            relationships);

        filtered.Should().ContainSingle();
    }

    [Fact]
    public void FilterKnownRelationships_accepts_relationship_when_additional_endpoint_keys_supply_missing_source()
    {
        List<ManifestService> services =
        [
            new ManifestService { ServiceName = "api", ServiceId = "svc-api" },
        ];

        List<ManifestDatastore> datastores =
        [
            new ManifestDatastore { DatastoreName = "sql", DatastoreId = "ds-sql" },
        ];

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = "external-api",
                TargetId = "sql",
                RelationshipType = RelationshipType.ReadsFrom
            }
        ];

        List<ManifestRelationship> filtered = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            ["external-api"],
            services,
            datastores,
            relationships);

        filtered.Should().ContainSingle();
    }

    [Fact]
    public void FilterKnownRelationships_accepts_relationship_when_additional_endpoint_keys_supply_missing_source_and_target()
    {
        List<ManifestService> services =
        [
            new ManifestService { ServiceName = "api", ServiceId = "svc-api" },
        ];

        List<ManifestDatastore> datastores =
        [
            new ManifestDatastore { DatastoreName = "sql", DatastoreId = "ds-sql" },
        ];

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = "external-api",
                TargetId = "external-sql",
                RelationshipType = RelationshipType.ReadsFrom
            }
        ];

        List<ManifestRelationship> filtered = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            ["external-api", "external-sql"],
            services,
            datastores,
            relationships);

        filtered.Should().ContainSingle();
    }

    [Fact]
    public void FilterKnownRelationships_rejects_relationship_when_additional_endpoint_keys_do_not_cover_unknown_endpoints()
    {
        List<ManifestService> services =
        [
            new ManifestService { ServiceName = "api", ServiceId = "svc-api" },
        ];

        List<ManifestDatastore> datastores =
        [
            new ManifestDatastore { DatastoreName = "sql", DatastoreId = "ds-sql" },
        ];

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = "external-api",
                TargetId = "external-sql",
                RelationshipType = RelationshipType.ReadsFrom
            }
        ];

        List<ManifestRelationship> filtered = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            ["external-api"],
            services,
            datastores,
            relationships);

        filtered.Should().BeEmpty();
    }

    [Fact]
    public void FilterKnownRelationships_rejects_relationship_when_additional_endpoint_keys_cover_only_target()
    {
        List<ManifestService> services =
        [
            new ManifestService { ServiceName = "api", ServiceId = "svc-api" },
        ];

        List<ManifestDatastore> datastores =
        [
            new ManifestDatastore { DatastoreName = "sql", DatastoreId = "ds-sql" },
        ];

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = "external-api",
                TargetId = "external-sql",
                RelationshipType = RelationshipType.ReadsFrom
            }
        ];

        List<ManifestRelationship> filtered = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            ["external-sql"],
            services,
            datastores,
            relationships);

        filtered.Should().BeEmpty();
    }

    [Fact]
    public void FilterKnownRelationships_rejects_relationship_when_additional_endpoint_keys_cover_only_source()
    {
        List<ManifestService> services =
        [
            new ManifestService { ServiceName = "api", ServiceId = "svc-api" },
        ];

        List<ManifestDatastore> datastores =
        [
            new ManifestDatastore { DatastoreName = "sql", DatastoreId = "ds-sql" },
        ];

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = "external-api",
                TargetId = "external-sql",
                RelationshipType = RelationshipType.ReadsFrom
            }
        ];

        List<ManifestRelationship> filtered = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            ["external-api"],
            services,
            datastores,
            relationships);

        filtered.Should().BeEmpty();
    }

    [Fact]
    public void FilterKnownRelationships_rejects_relationship_when_additional_endpoint_keys_are_empty_and_endpoints_unknown()
    {
        List<ManifestService> services =
        [
            new ManifestService { ServiceName = "api", ServiceId = "svc-api" },
        ];

        List<ManifestDatastore> datastores =
        [
            new ManifestDatastore { DatastoreName = "sql", DatastoreId = "ds-sql" },
        ];

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = "external-api",
                TargetId = "external-sql",
                RelationshipType = RelationshipType.ReadsFrom
            }
        ];

        List<ManifestRelationship> filtered = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            [],
            services,
            datastores,
            relationships);

        filtered.Should().BeEmpty();
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForDatastore_returns_true_when_manifest_source_id_matches_graph_terraform_source_id()
    {
        const string terraformSourceId = "azurerm_mssql_server.main";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "ds-sql",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "sql",
                Category = GraphTopologyCategories.Data,
                SourceType = "Terraform",
                SourceId = terraformSourceId,
                Properties = new()
            }
        ];

        ManifestDatastore datastore = new()
        {
            DatastoreName = "other",
            DatastoreId = terraformSourceId
        };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForDatastore(datastore, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("ds-sql");
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForService_returns_true_when_manifest_source_id_matches_graph_terraform_source_id()
    {
        const string terraformSourceId = "azurerm_app_service.main";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "svc-api",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "api",
                Category = GraphTopologyCategories.Compute,
                SourceType = "Terraform",
                SourceId = terraformSourceId,
                Properties = new()
            }
        ];

        ManifestService service = new()
        {
            ServiceName = "other",
            ServiceId = terraformSourceId
        };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForService(service, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("svc-api");
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForService_returns_true_when_manifest_service_name_matches_graph_terraform_source_id()
    {
        const string terraformSourceId = "azurerm_linux_web_app.app";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "svc-api",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "api",
                Category = GraphTopologyCategories.Compute,
                SourceType = "Terraform",
                SourceId = terraformSourceId,
                Properties = new()
            }
        ];

        ManifestService service = new()
        {
            ServiceName = terraformSourceId,
            ServiceId = "svc-other"
        };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForService(service, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("svc-api");
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForDatastore_returns_true_when_manifest_datastore_name_matches_graph_terraform_source_id()
    {
        const string terraformSourceId = "azurerm_mssql_server.main";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "ds-sql",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "sql",
                Category = GraphTopologyCategories.Data,
                SourceType = "Terraform",
                SourceId = terraformSourceId,
                Properties = new()
            }
        ];

        ManifestDatastore datastore = new()
        {
            DatastoreName = terraformSourceId,
            DatastoreId = "ds-other"
        };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForDatastore(datastore, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("ds-sql");
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForDatastore_returns_true_when_manifest_datastore_id_matches_graph_terraform_source_id()
    {
        const string terraformSourceId = "azurerm_mssql_server.main";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "ds-sql",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "sql",
                Category = GraphTopologyCategories.Data,
                SourceType = "Terraform",
                SourceId = terraformSourceId,
                Properties = new()
            }
        ];

        ManifestDatastore datastore = new()
        {
            DatastoreName = "other",
            DatastoreId = terraformSourceId
        };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForDatastore(datastore, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("ds-sql");
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForService_returns_true_when_manifest_service_id_matches_graph_terraform_source_id_on_label_index()
    {
        const string terraformSourceId = "azurerm_app_service.main";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "svc-api",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = terraformSourceId,
                Category = GraphTopologyCategories.Compute,
                SourceType = "Terraform",
                SourceId = terraformSourceId,
                Properties = new()
            }
        ];

        ManifestService service = new()
        {
            ServiceName = "api",
            ServiceId = terraformSourceId
        };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForService(service, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("svc-api");
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForDatastore_returns_true_when_manifest_datastore_id_matches_graph_terraform_source_id_case_insensitively()
    {
        const string terraformSourceId = "azurerm_mssql_server.main";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "ds-sql",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "sql",
                Category = GraphTopologyCategories.Data,
                SourceType = "Terraform",
                SourceId = terraformSourceId,
                Properties = new()
            }
        ];

        ManifestDatastore datastore = new()
        {
            DatastoreName = "other",
            DatastoreId = terraformSourceId.ToUpperInvariant()
        };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForDatastore(datastore, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("ds-sql");
    }

    [Fact]
    public void FilterKnownRelationships_keeps_relationship_when_endpoints_use_terraform_source_ids_from_declared_manifest_services_and_datastores()
    {
        const string serviceTerraformId = "azurerm_linux_web_app.app";
        const string datastoreTerraformId = "azurerm_mssql_database.db";

        List<ManifestService> services =
        [
            new()
            {
                ServiceName = "api",
                ServiceId = serviceTerraformId
            }
        ];

        List<ManifestDatastore> datastores =
        [
            new()
            {
                DatastoreName = "sql",
                DatastoreId = datastoreTerraformId
            }
        ];

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = serviceTerraformId,
                TargetId = datastoreTerraformId,
                RelationshipType = RelationshipType.ReadsFrom
            }
        ];

        List<ManifestRelationship> filtered = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            services,
            datastores,
            relationships);

        filtered.Should().ContainSingle(relationship =>
            relationship.SourceId == serviceTerraformId && relationship.TargetId == datastoreTerraformId);
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForService_returns_true_when_manifest_service_id_matches_graph_terraform_source_id_case_insensitively()
    {
        const string terraformSourceId = "azurerm_app_service.main";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "svc-api",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "api",
                Category = GraphTopologyCategories.Compute,
                SourceType = "Terraform",
                SourceId = terraformSourceId,
                Properties = new()
            }
        ];

        ManifestService service = new()
        {
            ServiceName = "other",
            ServiceId = terraformSourceId.ToUpperInvariant()
        };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForService(service, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("svc-api");
    }

    [Fact]
    public void FilterKnownRelationships_keeps_relationship_when_endpoints_use_terraform_addresses_on_manifest_service_and_datastore_names()
    {
        const string serviceTerraformId = "azurerm_linux_web_app.app";
        const string datastoreTerraformId = "azurerm_mssql_database.db";

        List<ManifestService> services =
        [
            new()
            {
                ServiceName = serviceTerraformId,
                ServiceId = "svc-api"
            }
        ];

        List<ManifestDatastore> datastores =
        [
            new()
            {
                DatastoreName = datastoreTerraformId,
                DatastoreId = "ds-sql"
            }
        ];

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = serviceTerraformId,
                TargetId = datastoreTerraformId,
                RelationshipType = RelationshipType.ReadsFrom
            }
        ];

        List<ManifestRelationship> filtered = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            services,
            datastores,
            relationships);

        filtered.Should().ContainSingle(relationship =>
            relationship.SourceId == serviceTerraformId && relationship.TargetId == datastoreTerraformId);
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForDatastore_returns_true_when_manifest_datastore_name_matches_graph_terraform_source_id_case_insensitively()
    {
        const string terraformSourceId = "azurerm_mssql_server.main";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "ds-sql",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "sql",
                Category = GraphTopologyCategories.Data,
                SourceType = "Terraform",
                SourceId = terraformSourceId,
                Properties = new()
            }
        ];

        ManifestDatastore datastore = new()
        {
            DatastoreName = terraformSourceId.ToUpperInvariant(),
            DatastoreId = "ds-other"
        };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForDatastore(datastore, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("ds-sql");
    }

    [Fact]
    public void FilterKnownRelationships_keeps_relationship_when_declared_terraform_source_ids_differ_only_in_case_from_relationship_endpoints()
    {
        const string serviceTerraformId = "azurerm_linux_web_app.app";
        const string datastoreTerraformId = "azurerm_mssql_database.db";

        List<ManifestService> services =
        [
            new()
            {
                ServiceName = "api",
                ServiceId = serviceTerraformId
            }
        ];

        List<ManifestDatastore> datastores =
        [
            new()
            {
                DatastoreName = "sql",
                DatastoreId = datastoreTerraformId
            }
        ];

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = serviceTerraformId.ToUpperInvariant(),
                TargetId = datastoreTerraformId.ToUpperInvariant(),
                RelationshipType = RelationshipType.ReadsFrom
            }
        ];

        List<ManifestRelationship> filtered = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            services,
            datastores,
            relationships);

        filtered.Should().ContainSingle(relationship =>
            relationship.SourceId == serviceTerraformId.ToUpperInvariant()
            && relationship.TargetId == datastoreTerraformId.ToUpperInvariant());
    }

    [Fact]
    public void AddGraphNodeEndpointKeys_indexes_terraform_source_id_from_topology_resource_node()
    {
        const string terraformSourceId = "azurerm_linux_web_app.app";

        GraphNode node = new()
        {
            NodeId = "svc-api",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "api",
            Category = GraphTopologyCategories.Compute,
            SourceType = "Terraform",
            SourceId = terraformSourceId,
            Properties = new()
        };

        HashSet<string> knownEndpointKeys = new(StringComparer.OrdinalIgnoreCase);
        TopologyProposalRelationshipEndpointIndex.AddGraphNodeEndpointKeys(knownEndpointKeys, node);

        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown(terraformSourceId, knownEndpointKeys)
            .Should()
            .BeTrue();
        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown(terraformSourceId.ToUpperInvariant(), knownEndpointKeys)
            .Should()
            .BeTrue();
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForService_returns_true_when_manifest_service_name_matches_graph_terraform_source_id_case_insensitively()
    {
        const string terraformSourceId = "azurerm_app_service.main";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "svc-api",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "api",
                Category = GraphTopologyCategories.Compute,
                SourceType = "Terraform",
                SourceId = terraformSourceId,
                Properties = new()
            }
        ];

        ManifestService service = new()
        {
            ServiceName = terraformSourceId.ToUpperInvariant(),
            ServiceId = "svc-other"
        };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForService(service, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("svc-api");
    }

    [Fact]
    public void FilterKnownRelationships_keeps_relationship_when_terraform_names_on_manifest_differ_only_in_case_from_relationship_endpoints()
    {
        const string serviceTerraformId = "azurerm_linux_web_app.app";
        const string datastoreTerraformId = "azurerm_mssql_database.db";

        List<ManifestService> services =
        [
            new()
            {
                ServiceName = serviceTerraformId,
                ServiceId = "svc-api"
            }
        ];

        List<ManifestDatastore> datastores =
        [
            new()
            {
                DatastoreName = datastoreTerraformId,
                DatastoreId = "ds-sql"
            }
        ];

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = serviceTerraformId.ToUpperInvariant(),
                TargetId = datastoreTerraformId.ToUpperInvariant(),
                RelationshipType = RelationshipType.ReadsFrom
            }
        ];

        List<ManifestRelationship> filtered = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            services,
            datastores,
            relationships);

        filtered.Should().ContainSingle();
    }

    [Fact]
    public void AddGraphNodeEndpointKeys_indexes_arm_source_id_from_topology_resource_node()
    {
        const string armSourceId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";

        GraphNode node = new()
        {
            NodeId = "ds-sql",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "sql",
            Category = GraphTopologyCategories.Data,
            SourceType = "ARM",
            SourceId = armSourceId,
            Properties = new()
        };

        HashSet<string> knownEndpointKeys = new(StringComparer.OrdinalIgnoreCase);
        TopologyProposalRelationshipEndpointIndex.AddGraphNodeEndpointKeys(knownEndpointKeys, node);

        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown(armSourceId, knownEndpointKeys)
            .Should()
            .BeTrue();
        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown(armSourceId.ToUpperInvariant(), knownEndpointKeys)
            .Should()
            .BeTrue();
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForDatastore_returns_true_when_datastore_id_matches_arm_source_id_on_node_case_insensitively()
    {
        const string armSourceId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "ds-sql",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "sql",
                Category = GraphTopologyCategories.Data,
                SourceType = "ARM",
                SourceId = armSourceId,
                Properties = new Dictionary<string, string>()
            }
        ];

        ManifestDatastore datastore = new()
        {
            DatastoreName = "other",
            DatastoreId = armSourceId.ToUpperInvariant()
        };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForDatastore(datastore, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("ds-sql");
    }

    [Fact]
    public void FilterKnownRelationships_keeps_relationship_when_additional_endpoint_keys_supply_terraform_ids_case_insensitively()
    {
        const string serviceTerraformId = "azurerm_linux_web_app.app";
        const string datastoreTerraformId = "azurerm_mssql_database.db";

        List<ManifestService> services = [];
        List<ManifestDatastore> datastores = [];

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = serviceTerraformId.ToUpperInvariant(),
                TargetId = datastoreTerraformId.ToUpperInvariant(),
                RelationshipType = RelationshipType.ReadsFrom
            }
        ];

        List<ManifestRelationship> filtered = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            [serviceTerraformId, datastoreTerraformId],
            services,
            datastores,
            relationships);

        filtered.Should().ContainSingle();
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForService_returns_true_when_service_id_matches_arm_source_id_on_node_case_insensitively()
    {
        const string armSourceId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "svc-1",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "api",
                Category = GraphTopologyCategories.Compute,
                SourceType = "ARM",
                SourceId = armSourceId,
                Properties = new Dictionary<string, string>()
            }
        ];

        ManifestService service = new()
        {
            ServiceName = "other",
            ServiceId = armSourceId.ToUpperInvariant()
        };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForService(service, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("svc-1");
    }

    [Fact]
    public void FilterKnownRelationships_keeps_relationship_when_additional_endpoint_keys_supply_arm_ids_case_insensitively()
    {
        const string sourceArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";
        const string targetArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";

        List<ManifestService> services = [];
        List<ManifestDatastore> datastores = [];

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = sourceArmId.ToUpperInvariant(),
                TargetId = targetArmId.ToUpperInvariant(),
                RelationshipType = RelationshipType.ReadsFrom
            }
        ];

        List<ManifestRelationship> filtered = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            [sourceArmId, targetArmId],
            services,
            datastores,
            relationships);

        filtered.Should().ContainSingle();
    }

    [Fact]
    public void FilterKnownRelationships_keeps_relationship_when_endpoints_use_arm_source_ids_from_declared_manifest_services_and_datastores()
    {
        const string serviceArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";
        const string datastoreArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";

        List<ManifestService> services =
        [
            new()
            {
                ServiceName = "api",
                ServiceId = serviceArmId
            }
        ];

        List<ManifestDatastore> datastores =
        [
            new()
            {
                DatastoreName = "sql",
                DatastoreId = datastoreArmId
            }
        ];

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = serviceArmId,
                TargetId = datastoreArmId,
                RelationshipType = RelationshipType.ReadsFrom
            }
        ];

        List<ManifestRelationship> filtered = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            services,
            datastores,
            relationships);

        filtered.Should().ContainSingle(relationship =>
            relationship.SourceId == serviceArmId && relationship.TargetId == datastoreArmId);
    }

    [Fact]
    public void FilterKnownRelationships_keeps_relationship_when_declared_arm_source_ids_differ_only_in_case_from_relationship_endpoints()
    {
        const string serviceArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";
        const string datastoreArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";

        List<ManifestService> services =
        [
            new()
            {
                ServiceName = "api",
                ServiceId = serviceArmId
            }
        ];

        List<ManifestDatastore> datastores =
        [
            new()
            {
                DatastoreName = "sql",
                DatastoreId = datastoreArmId
            }
        ];

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = serviceArmId.ToUpperInvariant(),
                TargetId = datastoreArmId.ToUpperInvariant(),
                RelationshipType = RelationshipType.ReadsFrom
            }
        ];

        List<ManifestRelationship> filtered = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            services,
            datastores,
            relationships);

        filtered.Should().ContainSingle();
    }

    [Fact]
    public void AddGraphNodeEndpointKeys_indexes_arm_resource_id_property_case_insensitively_for_merge_gate_keys()
    {
        const string armResourceId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";

        GraphNode node = new()
        {
            NodeId = "svc-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "api",
            Category = GraphTopologyCategories.Compute,
            Properties = new Dictionary<string, string> { ["resourceId"] = armResourceId }
        };

        HashSet<string> knownEndpointKeys = new(StringComparer.OrdinalIgnoreCase);
        TopologyProposalRelationshipEndpointIndex.AddGraphNodeEndpointKeys(knownEndpointKeys, node);

        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown(armResourceId.ToUpperInvariant(), knownEndpointKeys)
            .Should()
            .BeTrue();
    }

    [Fact]
    public void FilterKnownRelationships_keeps_relationship_when_endpoints_use_arm_addresses_on_manifest_service_and_datastore_names()
    {
        const string serviceArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";
        const string datastoreArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";

        List<ManifestService> services =
        [
            new()
            {
                ServiceName = serviceArmId,
                ServiceId = "svc-api"
            }
        ];

        List<ManifestDatastore> datastores =
        [
            new()
            {
                DatastoreName = datastoreArmId,
                DatastoreId = "ds-sql"
            }
        ];

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = serviceArmId,
                TargetId = datastoreArmId,
                RelationshipType = RelationshipType.ReadsFrom
            }
        ];

        List<ManifestRelationship> filtered = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            services,
            datastores,
            relationships);

        filtered.Should().ContainSingle(relationship =>
            relationship.SourceId == serviceArmId && relationship.TargetId == datastoreArmId);
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForDatastore_returns_true_when_datastore_name_matches_arm_source_id_on_node_case_insensitively()
    {
        const string armSourceId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "ds-sql",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "sql",
                Category = GraphTopologyCategories.Data,
                SourceType = "ARM",
                SourceId = armSourceId,
                Properties = new Dictionary<string, string>()
            }
        ];

        ManifestDatastore datastore = new()
        {
            DatastoreName = armSourceId.ToUpperInvariant(),
            DatastoreId = "ds-proposed"
        };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForDatastore(datastore, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("ds-sql");
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForService_returns_true_when_service_name_matches_arm_source_id_on_node_case_insensitively()
    {
        const string armSourceId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "svc-1",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "api",
                Category = GraphTopologyCategories.Compute,
                SourceType = "ARM",
                SourceId = armSourceId,
                Properties = new Dictionary<string, string>()
            }
        ];

        ManifestService service = new()
        {
            ServiceName = armSourceId.ToUpperInvariant(),
            ServiceId = "svc-proposed"
        };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForService(service, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("svc-1");
    }

    [Fact]
    public void FilterKnownRelationships_keeps_relationship_when_arm_addresses_on_manifest_service_and_datastore_names_differ_only_in_case()
    {
        const string serviceArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";
        const string datastoreArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";

        List<ManifestService> services =
        [
            new()
            {
                ServiceName = serviceArmId,
                ServiceId = "svc-api"
            }
        ];

        List<ManifestDatastore> datastores =
        [
            new()
            {
                DatastoreName = datastoreArmId,
                DatastoreId = "ds-sql"
            }
        ];

        List<ManifestRelationship> relationships =
        [
            new ManifestRelationship
            {
                SourceId = serviceArmId.ToUpperInvariant(),
                TargetId = datastoreArmId.ToUpperInvariant(),
                RelationshipType = RelationshipType.ReadsFrom
            }
        ];

        List<ManifestRelationship> filtered = TopologyProposalRelationshipEndpointIndex.FilterKnownRelationships(
            services,
            datastores,
            relationships);

        filtered.Should().ContainSingle();
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForDatastore_returns_true_when_datastore_name_matches_arm_resource_id_property_case_insensitively()
    {
        const string armResourceId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "ds-1",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "sql",
                Category = GraphTopologyCategories.Data,
                Properties = new Dictionary<string, string> { ["resourceId"] = armResourceId }
            }
        ];

        ManifestDatastore datastore = new()
        {
            DatastoreName = armResourceId.ToUpperInvariant(),
            DatastoreId = "ds-proposed"
        };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForDatastore(datastore, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("ds-1");
    }

    [Fact]
    public void TryResolveGraphTopologyNodeIdForService_returns_true_when_service_name_matches_arm_resource_id_property_case_insensitively()
    {
        const string armResourceId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";

        List<GraphNode> graphNodes =
        [
            new()
            {
                NodeId = "svc-1",
                NodeType = GraphNodeTypes.TopologyResource,
                Label = "api",
                Category = GraphTopologyCategories.Compute,
                Properties = new Dictionary<string, string> { ["resourceId"] = armResourceId }
            }
        ];

        ManifestService service = new()
        {
            ServiceName = armResourceId.ToUpperInvariant(),
            ServiceId = "svc-proposed"
        };

        TopologyProposalRelationshipEndpointIndex.TryResolveGraphTopologyNodeIdForService(service, graphNodes, out string nodeId)
            .Should()
            .BeTrue();

        nodeId.Should().Be("svc-1");
    }

    [Fact]
    public void AddGraphNodeResolutionKeys_includes_arm_source_id_field_case_insensitively_on_topology_resource_node()
    {
        const string armSourceId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";

        Dictionary<string, string> endpointKeyToNodeId = new(StringComparer.OrdinalIgnoreCase);

        GraphNode node = new()
        {
            NodeId = "svc-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "api",
            Category = GraphTopologyCategories.Compute,
            SourceType = "ARM",
            SourceId = armSourceId,
            Properties = new Dictionary<string, string>()
        };

        TopologyProposalRelationshipEndpointIndex.AddGraphNodeResolutionKeys(endpointKeyToNodeId, node);

        endpointKeyToNodeId[armSourceId.ToUpperInvariant()].Should().Be("svc-1");
    }

    [Fact]
    public void AddGraphNodeResolutionKeys_includes_terraform_source_id_field_case_insensitively_on_topology_resource_node()
    {
        const string terraformSourceId = "azurerm_linux_web_app.app";

        Dictionary<string, string> endpointKeyToNodeId = new(StringComparer.OrdinalIgnoreCase);

        GraphNode node = new()
        {
            NodeId = "svc-api",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "api",
            Category = GraphTopologyCategories.Compute,
            SourceType = "Terraform",
            SourceId = terraformSourceId,
            Properties = new Dictionary<string, string>()
        };

        TopologyProposalRelationshipEndpointIndex.AddGraphNodeResolutionKeys(endpointKeyToNodeId, node);

        endpointKeyToNodeId[terraformSourceId.ToUpperInvariant()].Should().Be("svc-api");
    }

    [Fact]
    public void AddGraphNodeEndpointKeys_indexes_tf_id_property_case_insensitively_when_value_is_arm_resource_id()
    {
        const string armResourceId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";

        GraphNode node = new()
        {
            NodeId = "svc-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "api",
            Category = GraphTopologyCategories.Compute,
            Properties = new Dictionary<string, string> { ["tf.id"] = armResourceId }
        };

        HashSet<string> knownEndpointKeys = new(StringComparer.OrdinalIgnoreCase);
        TopologyProposalRelationshipEndpointIndex.AddGraphNodeEndpointKeys(knownEndpointKeys, node);

        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown(armResourceId.ToUpperInvariant(), knownEndpointKeys)
            .Should()
            .BeTrue();
    }

    [Fact]
    public void AddGraphNodeEndpointKeys_indexes_tf_resource_id_property_case_insensitively_when_value_is_arm_resource_id()
    {
        const string armResourceId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";

        GraphNode node = new()
        {
            NodeId = "ds-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "sql",
            Category = GraphTopologyCategories.Data,
            Properties = new Dictionary<string, string> { ["tf.resource_id"] = armResourceId }
        };

        HashSet<string> knownEndpointKeys = new(StringComparer.OrdinalIgnoreCase);
        TopologyProposalRelationshipEndpointIndex.AddGraphNodeEndpointKeys(knownEndpointKeys, node);

        TopologyProposalRelationshipEndpointIndex.EndpointKeyIsKnown(armResourceId.ToUpperInvariant(), knownEndpointKeys)
            .Should()
            .BeTrue();
    }

    [Fact]
    public void AddGraphNodeResolutionKeys_includes_tf_id_property_case_insensitively_when_value_is_arm_resource_id()
    {
        const string armResourceId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";

        Dictionary<string, string> endpointKeyToNodeId = new(StringComparer.OrdinalIgnoreCase);

        GraphNode node = new()
        {
            NodeId = "svc-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "api",
            Category = GraphTopologyCategories.Compute,
            Properties = new Dictionary<string, string> { ["tf.id"] = armResourceId }
        };

        TopologyProposalRelationshipEndpointIndex.AddGraphNodeResolutionKeys(endpointKeyToNodeId, node);

        endpointKeyToNodeId[armResourceId.ToUpperInvariant()].Should().Be("svc-1");
    }

    [Fact]
    public void AddGraphNodeResolutionKeys_includes_tf_resource_id_property_case_insensitively_when_value_is_arm_resource_id()
    {
        const string armResourceId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";

        Dictionary<string, string> endpointKeyToNodeId = new(StringComparer.OrdinalIgnoreCase);

        GraphNode node = new()
        {
            NodeId = "ds-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "sql",
            Category = GraphTopologyCategories.Data,
            Properties = new Dictionary<string, string> { ["tf.resource_id"] = armResourceId }
        };

        TopologyProposalRelationshipEndpointIndex.AddGraphNodeResolutionKeys(endpointKeyToNodeId, node);

        endpointKeyToNodeId[armResourceId.ToUpperInvariant()].Should().Be("ds-1");
    }

    [Fact]
    public void AddGraphNodeResolutionKeys_includes_resourceId_property_case_insensitively_when_value_is_arm_resource_id()
    {
        const string armResourceId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";

        Dictionary<string, string> endpointKeyToNodeId = new(StringComparer.OrdinalIgnoreCase);

        GraphNode node = new()
        {
            NodeId = "svc-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "api",
            Category = GraphTopologyCategories.Compute,
            Properties = new Dictionary<string, string> { ["resourceId"] = armResourceId }
        };

        TopologyProposalRelationshipEndpointIndex.AddGraphNodeResolutionKeys(endpointKeyToNodeId, node);

        endpointKeyToNodeId[armResourceId.ToUpperInvariant()].Should().Be("svc-1");
    }

    [Fact]
    public void AddGraphNodeResolutionKeys_includes_mixed_resourceId_and_tf_id_property_values_case_insensitively()
    {
        const string appArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";
        const string sqlArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";

        Dictionary<string, string> endpointKeyToNodeId = new(StringComparer.OrdinalIgnoreCase);

        GraphNode compute = new()
        {
            NodeId = "svc-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "api",
            Category = GraphTopologyCategories.Compute,
            Properties = new Dictionary<string, string> { ["resourceId"] = appArmId }
        };

        GraphNode data = new()
        {
            NodeId = "ds-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "sql",
            Category = GraphTopologyCategories.Data,
            Properties = new Dictionary<string, string> { ["tf.id"] = sqlArmId }
        };

        TopologyProposalRelationshipEndpointIndex.AddGraphNodeResolutionKeys(endpointKeyToNodeId, compute);
        TopologyProposalRelationshipEndpointIndex.AddGraphNodeResolutionKeys(endpointKeyToNodeId, data);

        endpointKeyToNodeId[appArmId.ToUpperInvariant()].Should().Be("svc-1");
        endpointKeyToNodeId[sqlArmId.ToUpperInvariant()].Should().Be("ds-1");
    }

    [Fact]
    public void AddGraphNodeResolutionKeys_includes_mixed_resourceId_and_tf_resource_id_property_values_case_insensitively()
    {
        const string appArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";
        const string sqlArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";

        Dictionary<string, string> endpointKeyToNodeId = new(StringComparer.OrdinalIgnoreCase);

        GraphNode compute = new()
        {
            NodeId = "svc-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "api",
            Category = GraphTopologyCategories.Compute,
            Properties = new Dictionary<string, string> { ["resourceId"] = appArmId }
        };

        GraphNode data = new()
        {
            NodeId = "ds-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "sql",
            Category = GraphTopologyCategories.Data,
            Properties = new Dictionary<string, string> { ["tf.resource_id"] = sqlArmId }
        };

        TopologyProposalRelationshipEndpointIndex.AddGraphNodeResolutionKeys(endpointKeyToNodeId, compute);
        TopologyProposalRelationshipEndpointIndex.AddGraphNodeResolutionKeys(endpointKeyToNodeId, data);

        endpointKeyToNodeId[appArmId.ToUpperInvariant()].Should().Be("svc-1");
        endpointKeyToNodeId[sqlArmId.ToUpperInvariant()].Should().Be("ds-1");
    }

    [Fact]
    public void AddGraphNodeResolutionKeys_includes_mixed_tf_id_compute_and_resourceId_datastore_property_values_case_insensitively()
    {
        const string appArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";
        const string sqlArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";

        Dictionary<string, string> endpointKeyToNodeId = new(StringComparer.OrdinalIgnoreCase);

        GraphNode compute = new()
        {
            NodeId = "svc-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "api",
            Category = GraphTopologyCategories.Compute,
            Properties = new Dictionary<string, string> { ["tf.id"] = appArmId }
        };

        GraphNode data = new()
        {
            NodeId = "ds-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "sql",
            Category = GraphTopologyCategories.Data,
            Properties = new Dictionary<string, string> { ["resourceId"] = sqlArmId }
        };

        TopologyProposalRelationshipEndpointIndex.AddGraphNodeResolutionKeys(endpointKeyToNodeId, compute);
        TopologyProposalRelationshipEndpointIndex.AddGraphNodeResolutionKeys(endpointKeyToNodeId, data);

        endpointKeyToNodeId[appArmId.ToUpperInvariant()].Should().Be("svc-1");
        endpointKeyToNodeId[sqlArmId.ToUpperInvariant()].Should().Be("ds-1");
    }

    [Fact]
    public void AddGraphNodeResolutionKeys_includes_mixed_tf_resource_id_compute_and_resourceId_datastore_property_values_case_insensitively()
    {
        const string appArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";
        const string sqlArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";

        Dictionary<string, string> endpointKeyToNodeId = new(StringComparer.OrdinalIgnoreCase);

        GraphNode compute = new()
        {
            NodeId = "svc-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "api",
            Category = GraphTopologyCategories.Compute,
            Properties = new Dictionary<string, string> { ["tf.resource_id"] = appArmId }
        };

        GraphNode data = new()
        {
            NodeId = "ds-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "sql",
            Category = GraphTopologyCategories.Data,
            Properties = new Dictionary<string, string> { ["resourceId"] = sqlArmId }
        };

        TopologyProposalRelationshipEndpointIndex.AddGraphNodeResolutionKeys(endpointKeyToNodeId, compute);
        TopologyProposalRelationshipEndpointIndex.AddGraphNodeResolutionKeys(endpointKeyToNodeId, data);

        endpointKeyToNodeId[appArmId.ToUpperInvariant()].Should().Be("svc-1");
        endpointKeyToNodeId[sqlArmId.ToUpperInvariant()].Should().Be("ds-1");
    }

    [Fact]
    public void AddGraphNodeResolutionKeys_includes_homogeneous_tf_id_property_values_case_insensitively()
        => AddGraphNodeResolutionKeys_includes_homogeneous_property_values_case_insensitively("tf.id");

    [Fact]
    public void AddGraphNodeResolutionKeys_includes_homogeneous_tf_resource_id_property_values_case_insensitively()
        => AddGraphNodeResolutionKeys_includes_homogeneous_property_values_case_insensitively("tf.resource_id");

    [Fact]
    public void AddGraphNodeResolutionKeys_includes_homogeneous_resourceId_property_values_case_insensitively()
        => AddGraphNodeResolutionKeys_includes_homogeneous_property_values_case_insensitively("resourceId");

    private static void AddGraphNodeResolutionKeys_includes_homogeneous_property_values_case_insensitively(string propertyKey)
    {
        const string appArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.web/sites/api-app";
        const string sqlArmId =
            "/subscriptions/sub/resourcegroups/rg/providers/microsoft.sql/servers/sql-srv";

        Dictionary<string, string> endpointKeyToNodeId = new(StringComparer.OrdinalIgnoreCase);

        GraphNode compute = new()
        {
            NodeId = "svc-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "api",
            Category = GraphTopologyCategories.Compute,
            Properties = new Dictionary<string, string> { [propertyKey] = appArmId }
        };

        GraphNode data = new()
        {
            NodeId = "ds-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "sql",
            Category = GraphTopologyCategories.Data,
            Properties = new Dictionary<string, string> { [propertyKey] = sqlArmId }
        };

        TopologyProposalRelationshipEndpointIndex.AddGraphNodeResolutionKeys(endpointKeyToNodeId, compute);
        TopologyProposalRelationshipEndpointIndex.AddGraphNodeResolutionKeys(endpointKeyToNodeId, data);

        endpointKeyToNodeId[appArmId.ToUpperInvariant()].Should().Be("svc-1");
        endpointKeyToNodeId[sqlArmId.ToUpperInvariant()].Should().Be("ds-1");
    }

    [Fact]
    public void AddGraphNodeResolutionKeys_maps_canonical_arm_when_tf_resource_id_property_has_trailing_slash()
    {
        const string canonicalArmId =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Web/sites/api-app";
        const string slashArmId = canonicalArmId + "/";

        Dictionary<string, string> endpointKeyToNodeId = new(StringComparer.OrdinalIgnoreCase);

        GraphNode node = new()
        {
            NodeId = "svc-1",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "api",
            Category = GraphTopologyCategories.Compute,
            Properties = new Dictionary<string, string> { ["tf.resource_id"] = slashArmId }
        };

        TopologyProposalRelationshipEndpointIndex.AddGraphNodeResolutionKeys(endpointKeyToNodeId, node);

        endpointKeyToNodeId[canonicalArmId].Should().Be("svc-1");
    }

    [Fact]
    public void RelationshipReferencesExclusiveRejectedEndpoint_returns_true_for_rejected_terraform_service_id()
    {
        const string acceptedId = "azurerm_linux_virtual_machine.app[\"primary\"]";
        const string rejectedId = "azurerm_linux_virtual_machine.app[\"secondary\"]";

        HashSet<string> rejectedEndpointKeys = new(StringComparer.OrdinalIgnoreCase);

        TopologyProposalRelationshipEndpointIndex.RegisterRejectedManifestServiceEndpointKeys(
            rejectedEndpointKeys,
            new ManifestService
            {
                ServiceName = "app",
                ServiceId = rejectedId,
                ServiceType = ServiceType.Api,
                RuntimePlatform = RuntimePlatform.AppService,
            });

        List<ManifestService> acceptedServices =
        [
            new ManifestService
            {
                ServiceName = "app",
                ServiceId = acceptedId,
                ServiceType = ServiceType.Api,
                RuntimePlatform = RuntimePlatform.AppService,
            },
        ];

        ManifestRelationship relationship = new()
        {
            SourceId = rejectedId,
            TargetId = "external",
            RelationshipType = RelationshipType.Calls,
        };

        TopologyProposalRelationshipEndpointIndex.RelationshipReferencesExclusiveRejectedEndpoint(
                relationship,
                rejectedEndpointKeys,
                acceptedServices,
                [])
            .Should()
            .BeTrue();
    }
}
