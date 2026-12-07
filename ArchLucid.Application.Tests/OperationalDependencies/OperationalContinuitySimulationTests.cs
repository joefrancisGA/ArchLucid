using ArchLucid.Application.InfraEvidence.OperationalImpact;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;

using Microsoft.Extensions.Logging;

using Moq;

using DependencyNode = ArchLucid.Application.OperationalDependencies.OperationalDependencyNode;

namespace ArchLucid.Application.Tests.OperationalDependencies;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class OperationalContinuitySimulationTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 15, 0, 0, TimeSpan.Zero);
    private static readonly OperationalContinuityChange Revoke = new(OperationalContinuityChangeKind.IdentityGrant, "orders", "identity-edge", "grant-accounts-read");
    private static readonly OperationalContinuityChange Remove = new(OperationalContinuityChangeKind.SharedNetworkDependency, "orders", "network-edge", "link-private");

    [Fact]
    public void Redundant_shared_network_attachments_survive_one_subnet_loss_but_not_both()
    {
        OperationalDependencyScope scope = new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        OperationalDependencySnapshot source = new(OperationalDependencySource.AzureInventory, Guid.NewGuid(), "1", Now.AddMinutes(-3).UtcDateTime);
        const string primaryEdge = "network-primary";
        const string backupEdge = "network-backup";
        const string primaryControl = "attach-subnet-primary";
        const string backupControl = "attach-subnet-backup";
        OperationalDependencyGraph graph = new(scope, source,
        [
            new("orders", "Orders", OperationalDependencyNodeKind.Application, OperationalDependencyCriticality.Critical),
            new("subnet-primary", "Primary subnet", OperationalDependencyNodeKind.Network, OperationalDependencyCriticality.Standard),
            new("subnet-backup", "Backup subnet", OperationalDependencyNodeKind.Network, OperationalDependencyCriticality.Standard),
        ],
        [
            Edge("orders", "subnet-primary", OperationalDependencyKind.NetworkAttachment, primaryEdge),
            Edge("orders", "subnet-backup", OperationalDependencyKind.NetworkAttachment, backupEdge),
        ]);
        OperationalDependencyCoverageRequest request = OperationalDependencyCoverageRequest.TryCreate("orders", "production",
            Now.AddMinutes(-5), Now, null)!;
        OperationalDependencyCoverageAssessment coverage = OperationalDependencyCoverageEvaluator.Evaluate(graph, request, CancellationToken.None)!.Assessment!;
        OperationalContinuityContext context = new(scope, source, request.ServiceId, request.Environment, request.FromUtc, request.ToUtc);
        OperationalContinuityChange removePrimary = new(OperationalContinuityChangeKind.SharedNetworkDependency, "orders", primaryEdge, primaryControl);
        OperationalContinuityChange removeBackup = new(OperationalContinuityChangeKind.SharedNetworkDependency, "orders", backupEdge, backupControl);
        OperationalContinuityReceipt receipt = new(context, Now.AddMinutes(-2), Now.AddMinutes(2), true,
        [
            new("orders", OperationalAvailability.Available, "orders-network-baseline"),
            new("subnet-primary", OperationalAvailability.Available, "primary-baseline"),
            new("subnet-backup", OperationalAvailability.Available, "backup-baseline"),
        ],
        [
            new("orders", "redundant-subnets",
            [
                new(primaryEdge, "orders", "subnet-primary", OperationalContinuityChangeKind.SharedNetworkDependency, primaryControl, false),
                new(backupEdge, "orders", "subnet-backup", OperationalContinuityChangeKind.SharedNetworkDependency, backupControl, false),
            ],
            AlternativesAccountedFor: true, FailoverExercised: true, CapacityVerified: true, "subnet-failover-evidence"),
        ],
        new OperationalContinuityObjective(0, 300, "network-objective"));

        var primaryOnly = Assert.IsType<OperationalContinuityResult>(OperationalContinuitySimulation.Evaluate(
            graph, request, coverage, [removePrimary], receipt, Now));
        var single = Assert.Single(primaryOnly.Scenarios);
        Assert.Equal("available-in-modeled-scope", single.Services.Single(row => row.Id == "orders").Change);
        Assert.Equal(0, single.MinimumNewCriticalOutages);

        var combined = Assert.IsType<OperationalContinuityResult>(OperationalContinuitySimulation.Evaluate(
            graph, request, coverage, [removePrimary, removeBackup], receipt, Now));
        var both = Assert.Single(combined.Scenarios, row => row.Changes.Count == 2);
        Assert.Equal("new-modeled-outage", both.Services.Single(row => row.Id == "orders").Change);
        Assert.Equal(1, both.MinimumNewCriticalOutages);

        OperationalDependencyEdge Edge(string from, string to, OperationalDependencyKind kind, string recordId) =>
            new(from, to, kind, new(), new OperationalDependencyEvidence(source, recordId, kind.ToString(), ProvenanceKind.ObservedFact, null));
    }

    [Fact]
    public void Combined_changes_can_remove_both_qualified_paths_and_cascade_to_the_service()
    {
        var f = new Fixture();
        var result = Assert.IsType<OperationalContinuityResult>(f.Run([Revoke, Remove]));
        Assert.True(result.ModeledScopeComplete);
        Assert.Collection(result.Scenarios, SingleSurvives, SingleSurvives, combined =>
        {
            Assert.Equal(2, combined.Changes.Count);
            Assert.Equal("new-modeled-outage", combined.Services.Single(s => s.Id == "orders").Change);
            Assert.Equal("new-modeled-outage", combined.Services.Single(s => s.Id == "checkout").Change);
            Assert.Equal(2, combined.MinimumNewCriticalOutages);
            Assert.Equal(2, combined.MaximumNewCriticalOutages);
            Assert.Equal("modeled-outage-limit-exceeded", combined.CriticalOutageObjective);
            Assert.Equal("recovery-time-unverified", combined.RecoveryObjective);
        });
        Assert.Contains("new-modeled-outage", result.DiagramMermaid);
        Assert.Contains("Evidence: observed-orders", result.ReportMarkdown);
        Assert.Contains("objective-ticket", result.ReportMarkdown);
        Assert.Equal(3, f.Graph.Edges.Count);
    }

    [Fact]
    public void Single_change_results_keep_their_own_gate_when_actions_reverse_order()
    {
        var fixture = new Fixture();
        var receipt = fixture.Receipt with
        {
            Nodes = fixture.Receipt.Nodes.Select(node => node.NodeId == "private-link"
                ? node with { State = OperationalAvailability.Unavailable }
                : node).ToArray(),
        };
        var result = Assert.IsType<OperationalContinuityResult>(fixture.Run([Remove, Revoke], receipt));

        Assert.Collection(result.Scenarios,
            keepGrant =>
            {
                Assert.Equal(Remove, Assert.Single(keepGrant.Changes));
                Assert.Equal("available-in-modeled-scope", keepGrant.Services.Single(row => row.Id == "orders").Change.ToString());
            },
            removeGrant =>
            {
                Assert.Equal(Revoke, Assert.Single(removeGrant.Changes));
                Assert.Equal("new-modeled-outage", removeGrant.Services.Single(row => row.Id == "orders").Change.ToString());
            },
            combined => Assert.Equal(2, combined.MinimumNewCriticalOutages));
    }

    [Fact]
    public void Revoking_an_exact_grant_does_not_remove_the_identity_or_unrelated_access()
    {
        var f = new Fixture(sharedIdentity: true);
        var g = f.Receipt.Groups[0];
        var receipt = f.Receipt with
        {
            Groups =
            [
                g with { Alternatives = [g.Alternatives[0]] },
                g with { GroupId = "network-required", Alternatives = [g.Alternatives[1]] },
                ..f.Receipt.Groups.Skip(1),
            ],
        };
        var result = Assert.Single(Assert.IsType<OperationalContinuityResult>(f.Run([Revoke], receipt)).Scenarios);
        Assert.Equal("unavailable", result.Services.Single(s => s.Id == "orders").After);
        Assert.DoesNotContain(result.Services, row => row.Id == "workload-identity");
        var unrelated = result.Services.Single(s => s.Id == "payments");
        Assert.Equal("available", unrelated.After);
        Assert.Equal("not-in-recorded-change-path", unrelated.Change);
    }

    [Theory]
    [InlineData("unexercised")]
    [InlineData("capacity")]
    [InlineData("incomplete")]
    public void Missing_failover_or_alternatives_does_not_become_safety_or_definite_loss(string missing)
    {
        var f = new Fixture();
        var g = f.Receipt.Groups[0];
        var change = missing switch
        {
            "unexercised" => g with { FailoverExercised = false },
            "capacity" => g with { CapacityVerified = false },
            _ => g with { AlternativesAccountedFor = false },
        };
        var receipt = f.Receipt with { Groups = [change, f.Receipt.Groups[1]] };
        var result = Assert.IsType<OperationalContinuityResult>(f.Run([Revoke], receipt));
        Assert.False(result.ModeledScopeComplete);
        var scenario = Assert.Single(result.Scenarios);
        Assert.Equal("unknown", scenario.Services.Single(s => s.Id == "orders").After);
        Assert.Equal("unknown", scenario.CriticalOutageObjective);
        Assert.Equal(0, scenario.MinimumNewCriticalOutages);
        Assert.Equal(2, scenario.MaximumNewCriticalOutages);
    }

    [Theory]
    [InlineData("tenant")]
    [InlineData("workspace")]
    [InlineData("project")]
    [InlineData("snapshot")]
    [InlineData("version")]
    [InlineData("environment")]
    [InlineData("window")]
    [InlineData("expired")]
    [InlineData("future")]
    public void Mismatched_or_unusable_receipts_never_supply_a_prediction(string wrong)
    {
        var f = new Fixture();
        var context = f.Receipt.Context;
        var receipt = wrong switch
        {
            "tenant" => f.Receipt with { Context = context with { Scope = context.Scope with { TenantId = Guid.NewGuid() } } },
            "workspace" => f.Receipt with { Context = context with { Scope = context.Scope with { WorkspaceId = Guid.NewGuid() } } },
            "project" => f.Receipt with { Context = context with { Scope = context.Scope with { ProjectId = Guid.NewGuid() } } },
            "snapshot" => f.Receipt with { Context = context with { Source = context.Source with { SnapshotId = Guid.NewGuid() } } },
            "version" => f.Receipt with { Context = context with { Source = context.Source with { SourceVersion = "2" } } },
            "environment" => f.Receipt with { Context = context with { Environment = "dev" } },
            "window" => f.Receipt with { Context = context with { FromUtc = context.FromUtc.AddSeconds(1) } },
            "expired" => f.Receipt with { ExpiresAt = Now },
            _ => f.Receipt with { ObservedAt = Now.AddSeconds(1) },
        };
        var result = Assert.IsType<OperationalContinuityResult>(f.Run([Revoke], receipt));
        Assert.Equal("insufficient-evidence", result.Status);
        Assert.Empty(result.Scenarios);
        Assert.Empty(result.EvidenceIds);
    }

    [Fact]
    public void A_graph_relationship_is_not_proof_of_a_grant_and_an_unrelated_control_is_not_selected()
    {
        var f = new Fixture();
        var missing = Assert.IsType<OperationalContinuityResult>(OperationalContinuitySimulation.Evaluate(
            f.Graph, f.Request, f.Coverage, [Revoke], null, Now));
        Assert.Empty(missing.Scenarios);
        Assert.Empty(Assert.IsType<OperationalContinuityResult>(
            f.Run([Revoke with { ControlId = "another-grant" }])).Scenarios);
        Assert.Null(f.Run([Revoke with { RelationshipRecordId = "network-edge" }]));
    }

    [Fact]
    public void Cycle_without_independent_availability_anchor_terminates_and_stays_unknown()
    {
        var f = new Fixture(cycle: true);
        var result = Assert.IsType<OperationalContinuityResult>(f.Run([Remove]));
        var row = Assert.Single(Assert.Single(result.Scenarios).Services, s => s.Id == "orders");
        Assert.Equal("unknown", row.Before);
        Assert.Equal("unknown", row.After);
    }

    [Fact]
    public void An_unknown_outage_objective_does_not_default_to_zero_or_mean_safe()
    {
        var f = new Fixture();
        var receipt = f.Receipt with { Objective = null };
        var result = Assert.Single(Assert.IsType<OperationalContinuityResult>(f.Run([Revoke], receipt)).Scenarios);
        Assert.Equal("not-pinned", result.CriticalOutageObjective);
        Assert.Equal("not-pinned", result.RecoveryObjective);
    }


    [Fact]
    public void Recorded_zero_outages_and_an_absent_policy_have_distinct_results_for_the_same_outage()
    {
        var fixture = new Fixture();
        var changes = new[] { Revoke, Remove };
        var pinned = fixture.Receipt with { Objective = new(0, null, "approved-no-outage-objective") };
        var missing = fixture.Receipt with { Objective = null };

        var limited = Assert.IsType<OperationalContinuityResult>(fixture.Run(changes, pinned));
        var unpinned = Assert.IsType<OperationalContinuityResult>(fixture.Run(changes, missing));
        var limitedCombined = Assert.Single(limited.Scenarios, row => row.Changes.Count == 2);
        var unpinnedCombined = Assert.Single(unpinned.Scenarios, row => row.Changes.Count == 2);

        Assert.Equal(2, limitedCombined.MinimumNewCriticalOutages);
        Assert.Equal(limitedCombined.MinimumNewCriticalOutages, unpinnedCombined.MinimumNewCriticalOutages);
        Assert.Equal("modeled-outage-limit-exceeded", limitedCombined.CriticalOutageObjective);
        Assert.Equal("not-pinned", unpinnedCombined.CriticalOutageObjective);
        Assert.Contains("approved-no-outage-objective", limited.EvidenceIds);
        Assert.DoesNotContain("approved-no-outage-objective", unpinned.EvidenceIds);
    }

    [Fact]
    public async Task Existing_coverage_surfaces_share_the_same_advisory_projection_without_reclassifying_coverage()
    {
        var fixture = new Fixture();
        var noScenario = new PreviewSource(null);
        var reader = new OperationalContinuityPreviewReader(noScenario, new PreviewClock(Now));
        Assert.Same(fixture.Coverage, await reader.AppendAsync(fixture.Graph, fixture.Request, fixture.Coverage, CancellationToken.None));

        var recipe = new PreviewSource(new OperationalContinuityScenarioPackage(fixture.Receipt, [Revoke, Remove]));
        var publisher = new OperationalContinuityPreviewReader(recipe, new PreviewClock(Now));
        var result = await publisher.AppendAsync(fixture.Graph, fixture.Request, fixture.Coverage, CancellationToken.None);
        Assert.Equal(fixture.Receipt.Context, recipe.LastContext);
        Assert.Same(fixture.Coverage.Classes, result.Classes);
        Assert.Same(fixture.Coverage.Relationships, result.Relationships);
        Assert.StartsWith(fixture.Coverage.ReportMarkdown.TrimEnd(), result.ReportMarkdown);
        Assert.Contains("new-modeled-outage", result.DiagramMermaid, StringComparison.Ordinal);
        Assert.Contains("new-modeled-outage", result.ReportMarkdown, StringComparison.Ordinal);
        Assert.Contains("fnd119_n0", result.DiagramMermaid, StringComparison.Ordinal);
        Assert.Contains("Modeled operational continuity (not observed)", result.DiagramMermaid, StringComparison.Ordinal);

        var wrongScope = new PreviewSource(new OperationalContinuityScenarioPackage(fixture.Receipt with
        {
            Context = fixture.Receipt.Context with { Environment = "other" },
        }, [Revoke]));
        var wrongReader = new OperationalContinuityPreviewReader(wrongScope, new PreviewClock(Now));
        Assert.Same(fixture.Coverage, await wrongReader.AppendAsync(fixture.Graph, fixture.Request, fixture.Coverage, CancellationToken.None));
    }

    [Fact]
    public async Task Malformed_planning_facts_do_not_enter_the_continuity_preview()
    {
        var fixture = new Fixture();
        var malformed = new OperationalSafetyPlanningFacts(
            ProposedWindow: new OperationalPolicyWindow(Now, Now));
        var recipe = new PreviewSource(new OperationalContinuityScenarioPackage(fixture.Receipt, [Revoke], malformed));
        Mock<ILogger<OperationalContinuityPreviewReader>> logger = new();
        var reader = new OperationalContinuityPreviewReader(recipe, new PreviewClock(Now), logger: logger.Object);

        var result = await reader.AppendAsync(fixture.Graph, fixture.Request, fixture.Coverage, CancellationToken.None);

        Assert.Same(fixture.Coverage, result);
        string tenantId = fixture.Graph.Scope.TenantId.ToString();
        string snapshotId = fixture.Graph.Snapshot.SnapshotId.ToString();
        logger.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) =>
                    state.ToString()!.Contains("Rejecting operational continuity preview", StringComparison.Ordinal)
                    && state.ToString()!.Contains("planning-facts-invalid", StringComparison.Ordinal)
                    && state.ToString()!.Contains(tenantId, StringComparison.Ordinal)
                    && state.ToString()!.Contains(snapshotId, StringComparison.Ordinal)),
                It.IsAny<Exception?>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    private sealed class PreviewSource(OperationalContinuityScenarioPackage? package) : IOperationalContinuityEvidenceSource
    {
        public OperationalContinuityContext? LastContext { get; private set; }

        public Task<OperationalContinuityScenarioPackage?> ReadAsync(OperationalContinuityContext context, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            LastContext = context;
            return Task.FromResult(package);
        }
    }

    private sealed class PreviewClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private static void SingleSurvives(OperationalContinuityScenarioResult scenario)
    {
        Assert.Single(scenario.Changes);
        Assert.All(scenario.Services, row => Assert.Equal("available-in-modeled-scope", row.Change));
        Assert.Equal(0, scenario.MinimumNewCriticalOutages);
        Assert.Equal(0, scenario.MaximumNewCriticalOutages);
        Assert.Equal("within-modeled-outage-limit", scenario.CriticalOutageObjective);
    }

    private sealed class Fixture
    {
        public Fixture(bool cycle = false, bool sharedIdentity = false)
        {
            OperationalDependencyScope scope = new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
            OperationalDependencySnapshot source = new(OperationalDependencySource.AzureInventory, Guid.NewGuid(), "1", Now.AddMinutes(-3).UtcDateTime);
            List<DependencyNode> nodes =
            [
                new("checkout", "Checkout", OperationalDependencyNodeKind.BusinessService, OperationalDependencyCriticality.Critical),
                new("orders", "Orders", OperationalDependencyNodeKind.Application, OperationalDependencyCriticality.Critical),
                new("workload-identity", "Workload identity", OperationalDependencyNodeKind.Identity, OperationalDependencyCriticality.Standard),
                new("private-link", "Private link", OperationalDependencyNodeKind.Network, OperationalDependencyCriticality.Standard),
            ];
            List<OperationalDependencyEdge> edges =
            [
                Edge("orders", "workload-identity", OperationalDependencyKind.Identity, "identity-edge"),
                Edge("orders", "private-link", OperationalDependencyKind.NetworkAttachment, "network-edge"),
                Edge("checkout", "orders", OperationalDependencyKind.Service, "service-edge"),
            ];
            List<OperationalContinuityGroup> groups =
            [
                new("orders", "data-route",
                    [new("identity-edge", "orders", "workload-identity", OperationalContinuityChangeKind.IdentityGrant, Revoke.ControlId, false),
                     new("network-edge", "orders", "private-link", OperationalContinuityChangeKind.SharedNetworkDependency, Remove.ControlId, false)],
                    true, true, true, "route-alternatives"),
                new("checkout", "service", [new("service-edge", "checkout", "orders", null, null, false)],
                    true, false, false, "checkout-requires-orders"),
            ];
            if (sharedIdentity)
            {
                nodes.Add(new("payments", "Payments", OperationalDependencyNodeKind.Application, OperationalDependencyCriticality.Standard));
                edges.Add(Edge("checkout", "payments", OperationalDependencyKind.Service, "checkout-payments"));
                edges.Add(Edge("payments", "workload-identity", OperationalDependencyKind.Identity, "payments-identity"));
                groups.Add(new("checkout", "payments", [new("checkout-payments", "checkout", "payments", null, null, false)],
                    true, false, false, "checkout-requires-payments"));
                groups.Add(new("payments", "identity", [new("payments-identity", "payments", "workload-identity",
                    OperationalContinuityChangeKind.IdentityGrant, "grant-payments-read", false)],
                    true, false, false, "payments-own-grant"));
            }

            if (cycle)
            {
                edges.Add(Edge("orders", "checkout", OperationalDependencyKind.Service, "cycle"));
                groups.Add(new("orders", "cycle", [new("cycle", "orders", "checkout", null, null, false)],
                    true, false, false, "cycle-observation"));
            }

            Graph = new OperationalDependencyGraph(scope, source, nodes, edges);
            Request = OperationalDependencyCoverageRequest.TryCreate("checkout", "production", Now.AddMinutes(-5), Now,
                dependencyClasses: null)!;
            Coverage = OperationalDependencyCoverageEvaluator.Evaluate(Graph, Request, CancellationToken.None)!.Assessment!;
            OperationalContinuityContext context = new(scope, source, Request.ServiceId, Request.Environment, Request.FromUtc, Request.ToUtc);
            Receipt = new OperationalContinuityReceipt(context, Now.AddMinutes(-2), Now.AddMinutes(2), true,
                nodes.Select(n => new OperationalContinuityNodeObservation(n.Id, OperationalAvailability.Available, "observed-" + n.Id))
                    .ToArray(), groups, new OperationalContinuityObjective(1, 300, "objective-ticket"));

            OperationalDependencyEdge Edge(string from, string to, OperationalDependencyKind kind, string recordId) =>
                new(from, to, kind, new(), new OperationalDependencyEvidence(source, recordId, kind.ToString(), ProvenanceKind.ObservedFact, null));
        }

        public OperationalDependencyGraph Graph { get; }
        public OperationalDependencyCoverageRequest Request { get; }
        public OperationalDependencyCoverageAssessment Coverage { get; }
        public OperationalContinuityReceipt Receipt { get; }

        public OperationalContinuityResult? Run(IReadOnlyList<OperationalContinuityChange> actions,
            OperationalContinuityReceipt? receipt = null) =>
            OperationalContinuitySimulation.Evaluate(Graph, Request, Coverage, actions, receipt ?? Receipt, Now);
    }
}
