using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.Tests.OperationalDependencies;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class OperationalDependencyCoverageEvaluatorTests
{
    private static readonly DateTimeOffset Start = new(2026, 11, 24, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset End = Start.AddDays(3);
    private const string Root = "graph:orders";
    private const string Endpoint = "graph:endpoint";

    [Fact]
    public void Observed_endpoint_and_unknown_dns_agree_in_json_diagram_and_report()
    {
        OperationalDependencyGraph graph = Graph([(Endpoint, OperationalDependencyKind.PrivateEndpointTarget, ProvenanceKind.ObservedFact)]);
        var result = Assessment(graph, Request("PrivateEndpointTarget,DnsConfiguration,ExternalIntegration"));
        var observed = Assert.Single(result.Relationships);
        Assert.Equal("verified", observed.Status);
        Assert.Equal(graph.Snapshot.SnapshotId, observed.Evidence.SnapshotId);
        Assert.Equal("record-0", observed.Evidence.RecordId);
        Assert.Equal("partial", result.Classes.Single(c => c.DependencyClass == "PrivateEndpointTarget").Status);
        Assert.Equal("unknown", result.Classes.Single(c => c.DependencyClass == "DnsConfiguration").Status);
        Assert.Contains("unobserved-external-dependencies-may-exist", result.Classes.Single(c => c.DependencyClass == "ExternalIntegration").Reasons);
        Assert.All(result.Classes, c => Assert.False(c.CanAssertScopedAbsence));
        Assert.Contains("PrivateEndpointTarget verified", result.DiagramMermaid, StringComparison.Ordinal);
        Assert.Contains("DnsConfiguration: unknown", result.DiagramMermaid, StringComparison.Ordinal);
        Assert.Contains("/ PrivateEndpointTarget / verified", result.ReportMarkdown, StringComparison.Ordinal);
        Assert.Contains("**DnsConfiguration: unknown.**", result.ReportMarkdown, StringComparison.Ordinal);
        Assert.Contains("record-0", result.ReportMarkdown, StringComparison.Ordinal);
    }

    [Fact]
    public void Successful_empty_capture_is_never_scoped_absence()
    {
        var result = Assessment(Graph([]), Request("DnsConfiguration"));
        var coverage = Assert.Single(result.Classes);
        Assert.Equal("unknown", coverage.Status);
        Assert.False(coverage.CanAssertScopedAbsence);
        Assert.Contains("no-relationship-was-observed-not-proof-of-absence", coverage.Reasons);
        Assert.Contains("Scoped absence: not established", result.ReportMarkdown, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(true, "stale")]
    [InlineData(false, "unknown")]
    public void Old_and_untimed_evidence_are_retained_but_not_verified(bool hasTime, string expected)
    {
        OperationalDependencyGraph graph = Graph([(Endpoint, OperationalDependencyKind.DnsConfiguration, ProvenanceKind.ObservedFact)],
            observed: hasTime ? Start.AddDays(-2).UtcDateTime : null, useDefaultTime: false);
        var result = Assessment(graph, Request("DnsConfiguration"));
        Assert.Equal(expected, Assert.Single(result.Relationships).Status);
        Assert.Equal("unknown", Assert.Single(result.Classes).Status);
        Assert.False(result.Classes[0].CanAssertScopedAbsence);
    }

    [Fact]
    public void Source_materialization_distinguishes_collection_permissions_and_unsupported_types()
    {
        var context = new OperationalDependencyScope(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Guid snapshotId = Guid.NewGuid();
        OperationalDependencyGraph graph = OperationalDependencyProjection.FromInventory(context, new AzureInventorySnapshotDetailReadModel
        {
            Header = new AzureInventorySnapshotRecord
            {
                TenantId = context.TenantId, WorkspaceId = context.WorkspaceId, ProjectId = context.ProjectId, SnapshotId = snapshotId,
                CaptureStatus = AzureInventoryCaptureStatus.Partial, WarningCount = 1,
                CompletenessWarningsJson = "[\"logic-app-connection:insufficient-permission\"]", CapturedUtc = Start.UtcDateTime,
            },
            Resources = [new AzureInventoryResourceRecord
            {
                TenantId = context.TenantId, SnapshotId = snapshotId, AzureResourceId = "/subscriptions/sub/resourceGroups/rg/providers/unknown/component/orders",
                IsUnknownType = true,
            }],
        }, CancellationToken.None)!;
        var request = OperationalDependencyCoverageRequest.TryCreate(Assert.Single(graph.Nodes).Id, "Prod", Start, End, "Identity")!;
        var coverage = Assert.Single(Assessment(graph, request).Classes);
        Assert.Contains("capture-reported-gaps", coverage.Reasons);
        Assert.Contains("capture-reported-insufficient-permissions", coverage.Reasons);
        Assert.Contains("capture-contains-unsupported-resource-types", coverage.Reasons);
        Assert.Contains("source-capability-not-established", coverage.Reasons);
        Assert.False(coverage.CanAssertScopedAbsence);
    }

    [Fact]
    public void Bounded_negative_is_accepted_only_with_the_exact_pinned_scope_and_check()
    {
        var graph = Graph([]);
        var request = Request("DnsConfiguration");
        var report = Assessment(graph, request, [Check(graph)]);
        var coverage = Assert.Single(report.Classes);
        Assert.Equal("no-dependency-observed", coverage.Status);
        Assert.True(coverage.CanAssertScopedAbsence);
        Assert.Equal("dns-probe-receipt", Assert.Single(coverage.Checks).RecordId);
        Assert.Contains("Scoped absence: recorded", report.ReportMarkdown, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("permission")]
    [InlineData("capability")]
    [InlineData("tenant")]
    [InlineData("workspace")]
    [InlineData("project")]
    [InlineData("environment")]
    [InlineData("service")]
    [InlineData("pin")]
    [InlineData("window")]
    public void A_probe_that_does_not_cover_the_requested_scope_never_proves_absence(string mismatch)
    {
        var graph = Graph([]);
        var check = Check(graph);
        check = mismatch switch
        {
            "permission" => check with { PermissionsVerified = false },
            "capability" => check with { CapabilityCoversScope = false },
            "tenant" => check with { Scope = graph.Scope with { TenantId = Guid.NewGuid() } },
            "workspace" => check with { Scope = graph.Scope with { WorkspaceId = Guid.NewGuid() } },
            "project" => check with { Scope = graph.Scope with { ProjectId = Guid.NewGuid() } },
            "environment" => check with { Environment = "staging" },
            "service" => check with { ServiceId = "graph:other" },
            "pin" => check with { Source = graph.Snapshot with { SnapshotId = Guid.NewGuid() } },
            _ => check with { FromUtc = Start.AddHours(1) },
        };
        var coverage = Assert.Single(Assessment(graph, Request("DnsConfiguration"), [check]).Classes);
        Assert.Equal("unknown", coverage.Status);
        Assert.False(coverage.CanAssertScopedAbsence);
        Assert.Empty(coverage.Checks);
    }

    [Fact]
    public void Positive_and_negative_observations_are_preserved_without_an_authoritative_conclusion()
    {
        var graph = Graph([(Endpoint, OperationalDependencyKind.DnsConfiguration, ProvenanceKind.ObservedFact)]);
        var result = Assessment(graph, Request("DnsConfiguration"), [Check(graph)]);
        var coverage = Assert.Single(result.Classes);
        Assert.Equal("conflicting", coverage.Status);
        Assert.Contains("contradictory-observations", coverage.Reasons);
        Assert.False(coverage.CanAssertScopedAbsence);
        Assert.Single(coverage.Checks);
        Assert.Equal("unknown", Assert.Single(result.Relationships).Status);
        Assert.Contains("conflicts-with-an-independent-scoped-check", result.ReportMarkdown, StringComparison.Ordinal);
    }

    [Fact]
    public void Mixed_source_pins_use_identical_evidence_rules_but_keep_distinct_source_identity()
    {
        var observations = new[] { (Endpoint, OperationalDependencyKind.Identity, (ProvenanceKind?)ProvenanceKind.HumanAssertion) };
        var architecture = Assessment(Graph(observations, source: OperationalDependencySource.ArchitectureGraph), Request("Identity"));
        var inventory = Assessment(Graph(observations), Request("Identity"));
        Assert.Equal("inferred", Assert.Single(architecture.Relationships).Status);
        Assert.Equal("inferred", Assert.Single(inventory.Relationships).Status);
        Assert.Equal("ArchitectureGraph", Assert.Single(architecture.Sources).Source);
        Assert.Equal("AzureInventory", Assert.Single(inventory.Sources).Source);
        Assert.NotEqual(architecture.Sources[0].SnapshotId, inventory.Sources[0].SnapshotId);
    }

    [Fact]
    public void Diagram_and_report_do_not_interpret_evidence_labels_as_markup()
    {
        string raw = "Orders\nclick n0 javascript:bad <img src=x> [link](https://bad.example)";
        var result = Assessment(Graph([], rootLabel: raw), Request("Service"));
        Assert.DoesNotContain("\nclick", result.DiagramMermaid, StringComparison.Ordinal);
        Assert.DoesNotContain("<img", result.DiagramMermaid, StringComparison.Ordinal);
        Assert.DoesNotContain("<img", result.ReportMarkdown, StringComparison.Ordinal);
        Assert.DoesNotContain("[link](", result.ReportMarkdown, StringComparison.Ordinal);
        Assert.Contains("&lt;img", result.ReportMarkdown, StringComparison.Ordinal);
    }

    [Fact]
    public void Truncated_output_carries_the_same_explicit_limit_in_all_representations()
    {
        var graph = Graph(Enumerable.Range(0, 510).Select(i =>
            ($"graph:n{i}", OperationalDependencyKind.Service, (ProvenanceKind?)ProvenanceKind.ObservedFact)).ToArray());
        var response = OperationalDependencyCoverageEvaluator.Evaluate(graph, Request("Service"))!;
        var assessment = response.Assessment!;
        Assert.True(response.TargetsTruncated);
        Assert.True(assessment.RelationshipsTruncated);
        Assert.Equal(500, assessment.Relationships.Count);
        Assert.Contains("Only the first 30 relationships", assessment.DiagramMermaid, StringComparison.Ordinal);
        Assert.Contains("Relationship output is truncated", assessment.ReportMarkdown, StringComparison.Ordinal);
    }

    [Fact]
    public void Invalid_class_tokens_windows_and_targets_are_not_silently_broadened()
    {
        var graph = Graph([]);
        Assert.Null(OperationalDependencyCoverageRequest.TryCreate(Root, "prod", Start, End, "3"));
        Assert.Null(OperationalDependencyCoverageRequest.TryCreate(Root, "prod", End, Start, "Identity"));
        Assert.Null(OperationalDependencyCoverageRequest.TryCreate(Root, "prod", Start, End.AddYears(2), "Identity"));
        Assert.Null(OperationalDependencyCoverageEvaluator.Evaluate(graph,
            OperationalDependencyCoverageRequest.TryCreate("graph:foreign", "prod", Start, End, "Identity")));
        Assert.Null(OperationalDependencyCoverageEvaluator.Evaluate(graph, null)!.Assessment);
    }

    private static OperationalDependencyGraph Graph(
        (string To, OperationalDependencyKind Kind, ProvenanceKind? Provenance)[] rows, DateTime? observed = null,
        bool useDefaultTime = true, string rootLabel = "Orders", OperationalDependencySource source = OperationalDependencySource.AzureInventory)
    {
        var scope = new OperationalDependencyScope(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var pin = new OperationalDependencySnapshot(source, Guid.NewGuid(), "native-v1", observed ?? (useDefaultTime ? Start.AddHours(1).UtcDateTime : null));
        var nodes = rows.Select(row => row.To).Distinct(StringComparer.Ordinal)
            .Select(id => new OperationalDependencyNode(id, id, OperationalDependencyNodeKind.Network, OperationalDependencyCriticality.Unspecified))
            .Append(new OperationalDependencyNode(Root, rootLabel, OperationalDependencyNodeKind.BusinessService, OperationalDependencyCriticality.Critical));
        return new OperationalDependencyGraph(scope, pin, nodes, rows.Select((row, i) => new OperationalDependencyEdge(Root, row.To,
            row.Kind, new OperationalDependencySemantics(), new OperationalDependencyEvidence(pin, $"record-{i}", "native-relation", row.Provenance, null))));
    }

    private static OperationalDependencyCoverageCheck Check(OperationalDependencyGraph graph) => new(
        graph.Scope, graph.Snapshot, Root, "prod", OperationalDependencyKind.DnsConfiguration, Start, End, true, true,
        OperationalDependencyCheckOutcome.Absent, "dns-probe-receipt");

    private static OperationalDependencyCoverageRequest Request(string classes) =>
        OperationalDependencyCoverageRequest.TryCreate(Root, "prod", Start, End, classes)!;

    private static OperationalDependencyCoverageAssessment Assessment(OperationalDependencyGraph graph,
        OperationalDependencyCoverageRequest request, OperationalDependencyCoverageCheck[]? checks = null) =>
        OperationalDependencyCoverageEvaluator.Evaluate(graph, request, checks ?? [])!.Assessment!;
}
