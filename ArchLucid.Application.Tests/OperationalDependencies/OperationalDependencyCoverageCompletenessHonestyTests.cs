using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.Tests.OperationalDependencies;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class OperationalDependencyCoverageCompletenessHonestyTests
{
    private static readonly DateTimeOffset Start = new(2026, 11, 24, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset End = Start.AddDays(3);
    private const string Root = "graph:orders";
    private const string Endpoint = "graph:endpoint";

    [Fact]
    public void Global_completeness_is_never_inferred_even_when_scoped_absence_is_recorded()
    {
        var scope = new OperationalDependencyScope(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var pin = new OperationalDependencySnapshot(OperationalDependencySource.AzureInventory, Guid.NewGuid(), "native-v1",
            Start.AddHours(1).UtcDateTime);
        var graph = new OperationalDependencyGraph(scope, pin,
            [new OperationalDependencyNode(Root, "Orders", OperationalDependencyNodeKind.BusinessService, OperationalDependencyCriticality.Critical)],
            []);
        var request = OperationalDependencyCoverageRequest.TryCreate(Root, "prod", Start, End, "DnsConfiguration")!;
        var check = new OperationalDependencyCoverageCheck(scope, pin, Root, "prod", OperationalDependencyKind.DnsConfiguration,
            Start, End, true, true, OperationalDependencyCheckOutcome.Absent, "dns-probe");
        var assessment = OperationalDependencyCoverageEvaluator.Evaluate(graph, request, [check])!.Assessment!;
        var honesty = OperationalDependencyCoverageCompletenessHonesty.Classify(assessment, targetsTruncated: false);

        Assert.False(honesty.MayInferGlobalCompleteness);
        Assert.True(honesty.MayInferServiceEnvironmentCompleteness);
        Assert.Contains("global-dependency-completeness-not-supported", honesty.LimitationCodes);
        Assert.Contains("Global dependency completeness: not supported", assessment.ReportMarkdown, StringComparison.Ordinal);
        Assert.DoesNotContain("Limitation: global-dependency-completeness-not-supported", assessment.ReportMarkdown,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Incomplete_inventory_discovery_forbids_service_environment_completeness()
    {
        var context = new OperationalDependencyScope(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Guid snapshotId = Guid.NewGuid();
        OperationalDependencyGraph graph = OperationalDependencyProjection.FromInventory(context, new AzureInventorySnapshotDetailReadModel
        {
            Header = new AzureInventorySnapshotRecord
            {
                TenantId = context.TenantId, WorkspaceId = context.WorkspaceId, ProjectId = context.ProjectId, SnapshotId = snapshotId,
                CaptureStatus = AzureInventoryCaptureStatus.Partial, WarningCount = 1,
                CompletenessWarningsJson = "[\"subnet:materialization-error\"]", CapturedUtc = Start.UtcDateTime,
            },
            Resources =
            [
                new AzureInventoryResourceRecord
                {
                    TenantId = context.TenantId, SnapshotId = snapshotId,
                    AzureResourceId = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Web/sites/orders",
                },
            ],
        }, CancellationToken.None)!;
        var request = OperationalDependencyCoverageRequest.TryCreate(Assert.Single(graph.Nodes).Id, "prod", Start, End,
            "NetworkAttachment")!;
        var assessment = OperationalDependencyCoverageEvaluator.Evaluate(graph, request, CancellationToken.None)!.Assessment!;
        var honesty = OperationalDependencyCoverageCompletenessHonesty.Classify(assessment, targetsTruncated: false,
            partialDiscovery: true);

        Assert.False(honesty.MayInferGlobalCompleteness);
        Assert.False(honesty.MayInferServiceEnvironmentCompleteness);
        Assert.Contains("incomplete-discovery-reported-gaps", honesty.LimitationCodes);
        Assert.Contains("dependency-class-not-complete:NetworkAttachment", honesty.LimitationCodes);
        Assert.Contains("## Interpretation limits", assessment.ReportMarkdown, StringComparison.Ordinal);
        Assert.Contains("Service-environment completeness: not established", assessment.ReportMarkdown, StringComparison.Ordinal);
        Assert.Contains("incomplete-discovery-reported-gaps", assessment.ReportMarkdown, StringComparison.Ordinal);
    }

    [Fact]
    public void Verified_private_endpoint_with_unknown_dns_does_not_imply_completeness()
    {
        OperationalDependencyGraph graph = Graph(
            [(Endpoint, OperationalDependencyKind.PrivateEndpointTarget, ProvenanceKind.ObservedFact)]);
        var request = OperationalDependencyCoverageRequest.TryCreate(Root, "prod", Start, End,
            "PrivateEndpointTarget,DnsConfiguration")!;
        var assessment = OperationalDependencyCoverageEvaluator.Evaluate(graph, request, CancellationToken.None)!.Assessment!;
        var honesty = OperationalDependencyCoverageCompletenessHonesty.Classify(assessment, targetsTruncated: false);

        Assert.False(honesty.MayInferServiceEnvironmentCompleteness);
        Assert.Contains("dependency-class-not-complete:DnsConfiguration", honesty.LimitationCodes);
        Assert.Contains("dependency-class-not-complete:PrivateEndpointTarget", honesty.LimitationCodes);
        Assert.Contains("verified-relationships-do-not-imply-class-completeness", honesty.LimitationCodes);
    }

    [Fact]
    public void Class_limitation_codes_follow_dependency_class_order()
    {
        OperationalDependencyClassCoverage later = new(
            "ZedClass", OperationalDependencyClassCoverageStatuses.Partial, false, [], "read-only", []);
        OperationalDependencyClassCoverage earlier = new(
            "AlphaClass", OperationalDependencyClassCoverageStatuses.Unknown, false, [], "read-only", []);
        OperationalDependencyCoverageAssessment assessment = new(
            1, "orders", "Orders", "prod", Start, End, [], [later, earlier], [], false, "", "");

        OperationalDependencyCoverageCompletenessHonesty.Assessment honesty =
            OperationalDependencyCoverageCompletenessHonesty.Classify(assessment, targetsTruncated: false);

        Assert.Equal(
            [
                "global-dependency-completeness-not-supported",
                "dependency-class-not-complete:AlphaClass",
                "dependency-class-not-complete:ZedClass",
            ],
            honesty.LimitationCodes);
    }

    private static OperationalDependencyGraph Graph(
        (string To, OperationalDependencyKind Kind, ProvenanceKind? Provenance)[] rows)
    {
        var scope = new OperationalDependencyScope(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var pin = new OperationalDependencySnapshot(OperationalDependencySource.AzureInventory, Guid.NewGuid(), "native-v1",
            Start.AddHours(1).UtcDateTime);
        var nodes = rows.Select(row => row.To).Distinct(StringComparer.Ordinal)
            .Select(id => new OperationalDependencyNode(id, id, OperationalDependencyNodeKind.Network, OperationalDependencyCriticality.Unspecified))
            .Append(new OperationalDependencyNode(Root, "Orders", OperationalDependencyNodeKind.BusinessService, OperationalDependencyCriticality.Critical));
        OperationalDependencyEdge[] edges = rows.Select((row, i) => new OperationalDependencyEdge(Root, row.To, row.Kind,
            new OperationalDependencySemantics(), new OperationalDependencyEvidence(pin, $"record-{i}", "native-relation", row.Provenance, null)))
            .ToArray();
        return new OperationalDependencyGraph(scope, pin, nodes, edges);
    }
}