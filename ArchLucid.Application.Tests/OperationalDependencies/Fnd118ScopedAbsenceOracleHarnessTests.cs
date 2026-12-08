using System.Text.Json;

using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.Tests.OperationalDependencies;

/// <summary>
/// FND-118 JSON oracle harness: independently authored cases pin scoped-absence receipts and negative controls
/// for the operational dependency coverage evaluator.
/// </summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class Fnd118ScopedAbsenceOracleHarnessTests
{
    private static readonly DateTimeOffset Start = new(2026, 11, 24, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset End = Start.AddDays(3);
    private const string Root = "graph:orders";
    private const string Endpoint = "graph:endpoint";

    [Fact]
    public async Task Pinned_scoped_absence_oracle_matches_evaluator_and_report_projection()
    {
        using JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(FindFixture()));
        Assert.Equal(1, document.RootElement.GetProperty("schemaVersion").GetInt32());

        foreach (JsonElement caseRow in document.RootElement.GetProperty("cases").EnumerateArray())
        {
            string id = caseRow.GetProperty("id").GetString()!;
            JsonElement expect = caseRow.GetProperty("expect");
            string dependencyClass = caseRow.GetProperty("fixture").GetProperty("dependencyClass").GetString()!;
            (OperationalDependencyGraph graph, OperationalDependencyCoverageCheck[] checks) = BuildFixture(caseRow.GetProperty("fixture"));

            OperationalDependencyCoverageRequest request =
                OperationalDependencyCoverageRequest.TryCreate(Root, "prod", Start, End, dependencyClass)!;

            OperationalDependencyCoverageAssessment assessment =
                OperationalDependencyCoverageEvaluator.Evaluate(graph, request, checks)!.Assessment!;

            OperationalDependencyClassCoverage coverage = Assert.Single(assessment.Classes);

            Assert.Equal(expect.GetProperty("classStatus").GetString(), coverage.Status);
            Assert.Equal(expect.GetProperty("canAssertScopedAbsence").GetBoolean(), coverage.CanAssertScopedAbsence);

            if (expect.TryGetProperty("reportContainsScopedAbsenceRecorded", out JsonElement recorded))
            {
                bool shouldContain = recorded.GetBoolean();
                bool contains = assessment.ReportMarkdown.Contains("Scoped absence: recorded", StringComparison.Ordinal);

                Assert.Equal(shouldContain, contains);
            }

            if (expect.TryGetProperty("includesReason", out JsonElement reason))
            {
                Assert.Contains(reason.GetString(), coverage.Reasons);
            }

            Assert.True(
                coverage.CanAssertScopedAbsence || coverage.Status is not ("no-dependency-observed" or "observed-within-scope"),
                $"Case '{id}' cannot claim scoped absence without a trusted receipt.");
        }
    }

    private static (OperationalDependencyGraph Graph, OperationalDependencyCoverageCheck[] Checks) BuildFixture(JsonElement fixture)
    {
        switch (fixture.GetProperty("kind").GetString())
        {
            case "trustedAbsentCheck":
            {
                OperationalDependencyGraph graph = EmptyGraph();
                return (graph, [ValidAbsentCheck(graph)]);
            }
            case "emptyGraphNoChecks":
                return (EmptyGraph(), []);
            case "checkEnvironmentMismatch":
            {
                OperationalDependencyGraph graph = EmptyGraph();
                return (graph, [ValidAbsentCheck(graph) with { Environment = "staging" }]);
            }
            case "conflictingDnsEdgeAndAbsentCheck":
            {
                OperationalDependencyGraph graph = GraphWithDnsEdge();
                return (graph, [ValidAbsentCheck(graph)]);
            }
            case "secureNowOfflineReplayAbsentCheck":
            {
                OperationalDependencyGraph graph = EmptyGraph();

                return (graph, [ValidAbsentCheck(graph) with { EvidenceRecordId = "securenow-offline-replay-receipt" }]);
            }
            case "secureNowOfflineReplayNoChecks":
                return (EmptyGraph(), []);
            default:
                throw new InvalidOperationException($"Unknown FND-118 fixture kind '{fixture.GetProperty("kind").GetString()}'.");
        }
    }

    private static OperationalDependencyGraph EmptyGraph() => Graph([]);

    private static OperationalDependencyGraph GraphWithDnsEdge() =>
        Graph([(Endpoint, OperationalDependencyKind.DnsConfiguration, ProvenanceKind.ObservedFact)]);

    private static OperationalDependencyGraph Graph(
        (string To, OperationalDependencyKind Kind, ProvenanceKind? Provenance)[] rows)
    {
        OperationalDependencyScope scope = new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        OperationalDependencySnapshot pin = new(
            OperationalDependencySource.AzureInventory,
            Guid.NewGuid(),
            "native-v1",
            Start.AddHours(1).UtcDateTime);
        IEnumerable<OperationalDependencyNode> nodes = rows.Select(row => row.To).Distinct(StringComparer.Ordinal)
            .Select(id => new OperationalDependencyNode(
                id,
                id,
                OperationalDependencyNodeKind.Network,
                OperationalDependencyCriticality.Unspecified))
            .Append(new OperationalDependencyNode(
                Root,
                "Orders",
                OperationalDependencyNodeKind.BusinessService,
                OperationalDependencyCriticality.Critical));
        OperationalDependencyEdge[] edges = rows.Select((row, index) => new OperationalDependencyEdge(
                Root,
                row.To,
                row.Kind,
                new OperationalDependencySemantics(),
                new OperationalDependencyEvidence(pin, $"record-{index}", "native-relation", row.Provenance, null)))
            .ToArray();

        return new OperationalDependencyGraph(scope, pin, nodes, edges);
    }

    private static OperationalDependencyCoverageCheck ValidAbsentCheck(OperationalDependencyGraph graph) =>
        new(
            graph.Scope,
            graph.Snapshot,
            Root,
            "prod",
            OperationalDependencyKind.DnsConfiguration,
            Start,
            End,
            true,
            true,
            OperationalDependencyCheckOutcome.Absent,
            "dns-probe-receipt");

    private static string FindFixture()
    {
        for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            string path = Path.Combine(dir.FullName, "tests", "assurance", "fnd118", "scoped-absence-oracle-cases.json");

            if (File.Exists(path))
            {
                return path;
            }
        }

        throw new FileNotFoundException("FND-118 scoped-absence oracle fixture is absent.");
    }
}