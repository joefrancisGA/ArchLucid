using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.Findings;
using ArchLucid.Decisioning.Models;
using ArchLucid.Decisioning.Services;
using ArchLucid.KnowledgeGraph;

using FluentAssertions;

namespace ArchLucid.Decisioning.Tests.Services;

[Trait("Category", "Unit")]
public sealed class RequirementSkuTierFindingEngineTests
{
    [Fact]
    public async Task AnalyzeAsync_emits_finding_when_zone_redundant_requirement_and_lrs_sku()
    {
        GraphSnapshot graph = BuildFixture(sku: "Standard_LRS", includeZoneRedundantText: true);

        RequirementSkuTierFindingEngine sut = new();

        IReadOnlyList<Finding> findings = await sut.AnalyzeAsync(graph, null, CancellationToken.None);

        Finding finding = findings.Should().ContainSingle().Subject;
        finding.EngineType.Should().Be("requirement-sku-tier");
        finding.Category.Should().Be("Requirement");
        finding.Title.Should().Contain("zone-redundant");
        finding.Title.Should().Contain("sql-pay-prod");
        finding.Title.Should().Contain("Standard_LRS");
        finding.Trace!.Notes.Should().Contain("evidence:graph-node:req-redundancy-1");
        finding.Trace!.Notes.Should().Contain("evidence:graph-node:sql-pay-prod");

        RequirementSkuTierFindingPayload payload =
            finding.Payload.Should().BeOfType<RequirementSkuTierFindingPayload>().Subject;

        payload.ObservedSku.Should().Be("Standard_LRS");
        payload.DatastoreNodeId.Should().Be("sql-pay-prod");
    }

    [Fact]
    public async Task AnalyzeAsync_populates_EvidenceRefs_from_datastore_arm_property()
    {
        const string armResourceId =
            "/subscriptions/11111111-1111-1111-1111-111111111111/resourceGroups/rg-pay/providers/Microsoft.Sql/servers/sql-pay-prod/databases/payments";

        GraphSnapshot graph = BuildFixture(
            sku: "Standard_LRS",
            includeZoneRedundantText: true,
            sqlArmResourceId: armResourceId);

        RequirementSkuTierFindingEngine sut = new();

        IReadOnlyList<Finding> findings = await sut.AnalyzeAsync(graph, null, CancellationToken.None);

        Finding finding = findings.Should().ContainSingle().Subject;
        finding.EvidenceRefs.Should().ContainSingle().Which.Should().Be(armResourceId);
        GenericArchitectureAdvicePatterns.HasConcreteEvidenceCitation(finding.EvidenceRefs).Should().BeTrue();
    }

    [Fact]
    public async Task AnalyzeAsync_emits_finding_when_zone_requirement_and_terraform_zone_redundant_false()
    {
        GraphSnapshot graph = BuildTerraformPropertyFixture("tf.zone_redundant", "false");

        RequirementSkuTierFindingEngine sut = new();

        IReadOnlyList<Finding> findings = await sut.AnalyzeAsync(graph, null, CancellationToken.None);

        Finding finding = findings.Should().ContainSingle().Subject;
        finding.EngineType.Should().Be("requirement-sku-tier");
        finding.Title.Should().Contain("zone-redundant");
        finding.Title.Should().Contain("sql-pay-prod");

        RequirementSkuTierFindingPayload payload =
            finding.Payload.Should().BeOfType<RequirementSkuTierFindingPayload>().Subject;

        payload.ObservedSku.Should().Be("zoneRedundant=false");
    }

    [Fact]
    public async Task AnalyzeAsync_emits_finding_when_zone_requirement_and_terraform_account_replication_lrs()
    {
        GraphSnapshot graph = BuildTerraformPropertyFixture("tf.account_replication_type", "lrs");

        RequirementSkuTierFindingEngine sut = new();

        IReadOnlyList<Finding> findings = await sut.AnalyzeAsync(graph, null, CancellationToken.None);

        findings.Should().ContainSingle();
    }

    [Fact]
    public async Task AnalyzeAsync_emits_none_when_terraform_zone_redundant_true()
    {
        GraphSnapshot graph = BuildTerraformPropertyFixture("tf.zone_redundant", "true");

        RequirementSkuTierFindingEngine sut = new();

        IReadOnlyList<Finding> findings = await sut.AnalyzeAsync(graph, null, CancellationToken.None);

        findings.Should().BeEmpty();
    }

    [Fact]
    public async Task AnalyzeAsync_emits_finding_when_ragrs_requirement_and_lrs_sku()
    {
        GraphSnapshot graph = BuildFixture(
            sku: "Standard_LRS",
            includeZoneRedundantText: false,
            requirementText: "Payment storage must use RAGRS.");

        RequirementSkuTierFindingEngine sut = new();

        IReadOnlyList<Finding> findings = await sut.AnalyzeAsync(graph, null, CancellationToken.None);

        Finding finding = findings.Should().ContainSingle().Subject;
        finding.Title.Should().Contain("geo-redundant");
        finding.Title.Should().Contain("Standard_LRS");
    }

    [Fact]
    public async Task AnalyzeAsync_emits_none_when_premium_zrs_sku()
    {
        GraphSnapshot graph = BuildFixture(sku: "Premium_ZRS", includeZoneRedundantText: true);

        RequirementSkuTierFindingEngine sut = new();

        IReadOnlyList<Finding> findings = await sut.AnalyzeAsync(graph, null, CancellationToken.None);

        findings.Should().BeEmpty();
    }

    [Fact]
    public async Task AnalyzeAsync_emits_finding_when_geo_redundant_requirement_and_zone_redundant_sku()
    {
        GraphSnapshot graph = BuildFixture(
            sku: "Premium_ZRS",
            includeZoneRedundantText: false,
            requirementText: "Payment storage must be geo-redundant.");

        RequirementSkuTierFindingEngine sut = new();

        IReadOnlyList<Finding> findings = await sut.AnalyzeAsync(graph, null, CancellationToken.None);

        Finding finding = findings.Should().ContainSingle().Subject;
        finding.Title.Should().Contain("geo-redundant");
        finding.Title.Should().Contain("Premium_ZRS");
    }

    [Fact]
    public async Task AnalyzeAsync_emits_finding_when_multi_region_requirement_and_grs_sku()
    {
        GraphSnapshot graph = BuildFixture(
            sku: "GRS",
            includeZoneRedundantText: false,
            requirementText: "Payment storage must be multi-region active-active.");

        RequirementSkuTierFindingEngine sut = new();

        IReadOnlyList<Finding> findings = await sut.AnalyzeAsync(graph, null, CancellationToken.None);

        Finding finding = findings.Should().ContainSingle().Subject;
        finding.Title.Should().Contain("multi-region");
        finding.Title.Should().Contain("GRS");
    }

    [Theory]
    [InlineData("Standard_GZRS")]
    [InlineData("Standard_RAGZRS")]
    public async Task AnalyzeAsync_emits_none_when_geo_redundant_requirement_and_geo_zone_sku(string sku)
    {
        GraphSnapshot graph = BuildFixture(
            sku: sku,
            includeZoneRedundantText: false,
            requirementText: "Payment storage must be geo-redundant.");

        RequirementSkuTierFindingEngine sut = new();

        IReadOnlyList<Finding> findings = await sut.AnalyzeAsync(graph, null, CancellationToken.None);

        findings.Should().BeEmpty();
    }

    [Fact]
    public async Task AnalyzeAsync_emits_none_when_sku_missing()
    {
        GraphSnapshot graph = BuildFixture(sku: null, includeZoneRedundantText: true);

        RequirementSkuTierFindingEngine sut = new();

        IReadOnlyList<Finding> findings = await sut.AnalyzeAsync(graph, null, CancellationToken.None);

        findings.Should().BeEmpty();
    }

    private static GraphSnapshot BuildTerraformPropertyFixture(string propertyKey, string propertyValue)
    {
        GraphSnapshot graph = BuildFixture(sku: null, includeZoneRedundantText: true);
        GraphNode sql = graph.Nodes.Single(node => node.NodeId == "sql-pay-prod");
        sql.Properties[propertyKey] = propertyValue;

        return graph;
    }

    private static GraphSnapshot BuildFixture(
        string? sku,
        bool includeZoneRedundantText,
        string? sqlArmResourceId = null,
        string? requirementText = null)
    {
        GraphNode requirement = new()
        {
            NodeId = "req-redundancy-1",
            NodeType = GraphNodeTypes.Requirement,
            Label = "Payment SQL",
            Properties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["text"] = requirementText
                    ?? (includeZoneRedundantText
                        ? "Payment SQL must be zone-redundant."
                        : "Payment SQL must be resilient."),
            },
        };

        GraphNode service = new()
        {
            NodeId = "svc-checkout",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "checkout-api",
            Properties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["category"] = GraphTopologyCategories.Compute,
            },
        };

        Dictionary<string, string> sqlProperties = new(StringComparer.OrdinalIgnoreCase)
        {
            ["category"] = GraphTopologyCategories.Data,
            ["terraformType"] = "azurerm_mssql_database",
        };

        if (sku is not null)
        {
            sqlProperties["sku"] = sku;
        }

        if (!string.IsNullOrWhiteSpace(sqlArmResourceId))
        {
            sqlProperties["resourceId"] = sqlArmResourceId;
        }

        GraphNode sql = new()
        {
            NodeId = "sql-pay-prod",
            NodeType = GraphNodeTypes.TopologyResource,
            Label = "sql-pay-prod",
            Properties = sqlProperties,
        };

        return new GraphSnapshot
        {
            Nodes = [requirement, service, sql],
            Edges =
            [
                new GraphEdge
                {
                    FromNodeId = requirement.NodeId,
                    ToNodeId = service.NodeId,
                    EdgeType = GraphEdgeTypes.RelatesTo,
                    Weight = 1.0,
                },
                new GraphEdge
                {
                    FromNodeId = service.NodeId,
                    ToNodeId = sql.NodeId,
                    EdgeType = GraphEdgeTypes.DependsOn,
                    Weight = 1.0,
                },
            ],
        };
    }
}
