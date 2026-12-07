using System.Text.Json;

using ArchLucid.Application.InfraEvidence.OperationalImpact;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.Tests.OperationalDependencies;

/// <summary>
/// FND-119 JSON oracle harness: independently authored cases pin read-only continuity simulation outcomes
/// for redundant attachments and combined identity/network counterfactuals.
/// </summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class Fnd119ContinuityOracleHarnessTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 15, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Pinned_continuity_oracle_matches_Evaluate_outcomes()
    {
        using JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(FindFixture()));
        Assert.Equal(1, document.RootElement.GetProperty("schemaVersion").GetInt32());

        foreach (JsonElement caseRow in document.RootElement.GetProperty("cases").EnumerateArray())
        {
            string id = caseRow.GetProperty("id").GetString()!;
            JsonElement expect = caseRow.GetProperty("expect");
            JsonElement fixtureElement = caseRow.GetProperty("fixture");
            ContinuityHarness harness = BuildHarness(fixtureElement);
            IReadOnlyList<OperationalContinuityChange> actions = ResolveActions(
                caseRow.GetProperty("actions"),
                harness);

            OperationalContinuityReceipt? receipt = ResolveReceipt(harness.Receipt, fixtureElement);

            object? result = OperationalContinuitySimulation.Evaluate(
                harness.Graph,
                harness.Request,
                harness.Coverage,
                actions,
                receipt,
                Now);

            Assert.Equal(expect.GetProperty("resultKind").GetString(), result switch
            {
                OperationalContinuityResult => "continuity",
                _ => result?.GetType().Name ?? "null",
            });

            var continuity = Assert.IsType<OperationalContinuityResult>(result);

            if (expect.TryGetProperty("status", out JsonElement statusElement))
            {
                Assert.Equal(statusElement.GetString(), (string)continuity.Status);
            }

            if (expect.TryGetProperty("modeledScopeComplete", out JsonElement completeElement))
            {
                Assert.Equal(completeElement.GetBoolean(), continuity.ModeledScopeComplete);
            }

            int scenarioCount = expect.TryGetProperty("scenarioCount", out JsonElement countElement)
                ? countElement.GetInt32()
                : 1;

            if (scenarioCount == 0)
            {
                Assert.Empty(continuity.Scenarios);
                continue;
            }

            OperationalContinuityScenarioResult scenario = Assert.Single(
                continuity.Scenarios,
                row => row.Changes.Count == actions.Count);

            string serviceId = expect.GetProperty("serviceId").GetString()!;
            OperationalContinuityServiceResult service = Assert.Single(
                scenario.Services,
                row => row.Id == serviceId);

            if (expect.TryGetProperty("serviceChange", out JsonElement changeElement))
            {
                Assert.Equal(changeElement.GetString(), (string)service.Change);
            }

            if (expect.TryGetProperty("serviceBefore", out JsonElement beforeElement))
            {
                Assert.Equal(beforeElement.GetString(), (string)service.Before);
            }

            if (expect.TryGetProperty("serviceAfter", out JsonElement afterElement))
            {
                Assert.Equal(afterElement.GetString(), (string)service.After);
            }

            Assert.Equal(expect.GetProperty("minimumNewCriticalOutages").GetInt32(), scenario.MinimumNewCriticalOutages);

            if (expect.TryGetProperty("maximumNewCriticalOutages", out JsonElement maximumElement))
            {
                Assert.Equal(maximumElement.GetInt32(), scenario.MaximumNewCriticalOutages);
            }

            if (expect.TryGetProperty("reportContainsModeledOutage", out JsonElement containsOutage)
                && containsOutage.GetBoolean())
            {
                Assert.Contains("new-modeled-outage", continuity.ReportMarkdown, StringComparison.Ordinal);
            }
        }
    }

    [Fact]
    public async Task Pinned_preview_oracle_preserves_coverage_or_appends_modeled_continuity()
    {
        using JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(FindPreviewFixture()));
        Assert.Equal(1, document.RootElement.GetProperty("schemaVersion").GetInt32());

        foreach (JsonElement caseRow in document.RootElement.GetProperty("cases").EnumerateArray())
        {
            JsonElement fixtureElement = caseRow.GetProperty("fixture");
            ContinuityHarness harness = BuildHarness(fixtureElement);
            IReadOnlyList<OperationalContinuityChange> actions = ResolveActions(caseRow.GetProperty("actions"), harness);
            OperationalContinuityReceipt receipt = ResolveReceipt(harness.Receipt, fixtureElement)!;
            bool expectUnchanged = caseRow.GetProperty("expect").GetProperty("coverageUnchanged").GetBoolean();
            RecipeSource source = new(
                expectUnchanged
                    ? new OperationalContinuityScenarioPackage(
                        receipt with { Context = receipt.Context with { Environment = "staging" } },
                        actions)
                    : new OperationalContinuityScenarioPackage(receipt, actions));
            OperationalContinuityPreviewReader reader = new(source, new FixedClock(Now));
            OperationalDependencyCoverageAssessment baseline = harness.Coverage;

            OperationalDependencyCoverageAssessment result = await reader.AppendAsync(
                harness.Graph,
                harness.Request,
                baseline,
                CancellationToken.None);

            if (expectUnchanged)
            {
                Assert.Same(baseline, result);
                continue;
            }

            Assert.Same(baseline.Classes, result.Classes);
            Assert.Same(baseline.Relationships, result.Relationships);
            JsonElement expect = caseRow.GetProperty("expect");
            Assert.Contains(expect.GetProperty("reportContains").GetString()!, result.ReportMarkdown, StringComparison.Ordinal);
            Assert.Contains(expect.GetProperty("diagramContains").GetString()!, result.DiagramMermaid, StringComparison.Ordinal);
        }
    }

    private static OperationalContinuityReceipt? ResolveReceipt(
        OperationalContinuityReceipt receipt,
        JsonElement fixture)
    {
        if (fixture.TryGetProperty("receiptModifier", out JsonElement modifierElement)
            && modifierElement.GetString() == "omit")
        {
            return null;
        }

        return ApplyReceiptModifier(receipt, fixture);
    }

    private static OperationalContinuityReceipt ApplyReceiptModifier(
        OperationalContinuityReceipt receipt,
        JsonElement fixture)
    {
        if (!fixture.TryGetProperty("receiptModifier", out JsonElement modifierElement))
        {
            return receipt;
        }

        return modifierElement.GetString() switch
        {
            "environment-mismatch" => receipt with
            {
                Context = receipt.Context with { Environment = "staging" },
            },
            "failover-not-exercised" => receipt with
            {
                Groups = receipt.Groups.Select((group, index) => index == 0
                    ? group with { FailoverExercised = false }
                    : group).ToArray(),
            },
            "alternatives-incomplete" => receipt with
            {
                Groups = receipt.Groups.Select((group, index) => index == 0
                    ? group with { AlternativesAccountedFor = false }
                    : group).ToArray(),
            },
            "omit" => receipt,
            var modifier => throw new InvalidOperationException($"Unknown FND-119 receipt modifier '{modifier}'."),
        };
    }

    private static IReadOnlyList<OperationalContinuityChange> ResolveActions(
        JsonElement actionsElement,
        ContinuityHarness harness) =>
        actionsElement.EnumerateArray().Select(element => element.GetString() switch
        {
            "remove-primary-subnet" => harness.RemovePrimarySubnet ?? throw new InvalidOperationException("Primary subnet action missing."),
            "remove-backup-subnet" => harness.RemoveBackupSubnet ?? throw new InvalidOperationException("Backup subnet action missing."),
            "revoke-workload-grant" => harness.RevokeWorkloadGrant ?? throw new InvalidOperationException("Workload grant action missing."),
            "remove-private-link" => harness.RemovePrivateLink ?? throw new InvalidOperationException("Private link action missing."),
            var action => throw new InvalidOperationException($"Unknown FND-119 action '{action}'."),
        }).ToArray();

    private static ContinuityHarness BuildHarness(JsonElement fixture) =>
        fixture.GetProperty("kind").GetString() switch
        {
            "redundantNetworkAttachments" => ContinuityHarness.RedundantNetworkAttachments(Now),
            "identityAndNetworkRoute" => ContinuityHarness.IdentityAndNetworkRoute(Now),
            "checkoutServiceCycle" => ContinuityHarness.CheckoutServiceCycle(Now),
            var kind => throw new InvalidOperationException($"Unknown FND-119 fixture kind '{kind}'."),
        };

    private sealed record ContinuityHarness(
        OperationalDependencyGraph Graph,
        OperationalDependencyCoverageRequest Request,
        OperationalDependencyCoverageAssessment Coverage,
        OperationalContinuityReceipt Receipt,
        OperationalContinuityChange? RemovePrimarySubnet,
        OperationalContinuityChange? RemoveBackupSubnet,
        OperationalContinuityChange? RevokeWorkloadGrant,
        OperationalContinuityChange? RemovePrivateLink)
    {
        public static ContinuityHarness RedundantNetworkAttachments(DateTimeOffset now)
        {
            OperationalDependencyScope scope = new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
            OperationalDependencySnapshot source = new(
                OperationalDependencySource.AzureInventory,
                Guid.NewGuid(),
                "1",
                now.AddMinutes(-3).UtcDateTime);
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
                Edge(source, "orders", "subnet-primary", OperationalDependencyKind.NetworkAttachment, primaryEdge),
                Edge(source, "orders", "subnet-backup", OperationalDependencyKind.NetworkAttachment, backupEdge),
            ]);
            OperationalDependencyCoverageRequest request = OperationalDependencyCoverageRequest.TryCreate(
                "orders", "production", now.AddMinutes(-5), now, null)!;
            OperationalDependencyCoverageAssessment coverage =
                OperationalDependencyCoverageEvaluator.Evaluate(graph, request, CancellationToken.None)!.Assessment!;
            OperationalContinuityContext context = new(
                scope, source, request.ServiceId, request.Environment, request.FromUtc, request.ToUtc);
            OperationalContinuityChange removePrimary = new(
                OperationalContinuityChangeKind.SharedNetworkDependency, "orders", primaryEdge, primaryControl);
            OperationalContinuityChange removeBackup = new(
                OperationalContinuityChangeKind.SharedNetworkDependency, "orders", backupEdge, backupControl);
            OperationalContinuityReceipt receipt = new(
                context,
                now.AddMinutes(-2),
                now.AddMinutes(2),
                true,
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
                    AlternativesAccountedFor: true,
                    FailoverExercised: true,
                    CapacityVerified: true,
                    "subnet-failover-evidence"),
                ],
                new OperationalContinuityObjective(0, 300, "network-objective"));

            return new(
                graph,
                request,
                coverage,
                receipt,
                removePrimary,
                removeBackup,
                RevokeWorkloadGrant: null,
                RemovePrivateLink: null);
        }

        public static ContinuityHarness IdentityAndNetworkRoute(DateTimeOffset now)
        {
            OperationalDependencyScope scope = new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
            OperationalDependencySnapshot source = new(
                OperationalDependencySource.AzureInventory,
                Guid.NewGuid(),
                "1",
                now.AddMinutes(-3).UtcDateTime);
            const string identityEdge = "identity-edge";
            const string networkEdge = "network-edge";
            OperationalContinuityChange revoke = new(
                OperationalContinuityChangeKind.IdentityGrant, "orders", identityEdge, "grant-accounts-read");
            OperationalContinuityChange remove = new(
                OperationalContinuityChangeKind.SharedNetworkDependency, "orders", networkEdge, "link-private");
            OperationalDependencyGraph graph = new(scope, source,
            [
                new("orders", "Orders", OperationalDependencyNodeKind.Application, OperationalDependencyCriticality.Critical),
                new("workload-identity", "Workload identity", OperationalDependencyNodeKind.Identity, OperationalDependencyCriticality.Standard),
                new("private-link", "Private link", OperationalDependencyNodeKind.Network, OperationalDependencyCriticality.Standard),
            ],
            [
                Edge(source, "orders", "workload-identity", OperationalDependencyKind.Identity, identityEdge),
                Edge(source, "orders", "private-link", OperationalDependencyKind.NetworkAttachment, networkEdge),
            ]);
            OperationalDependencyCoverageRequest request = OperationalDependencyCoverageRequest.TryCreate(
                "orders", "production", now.AddMinutes(-5), now, null)!;
            OperationalDependencyCoverageAssessment coverage =
                OperationalDependencyCoverageEvaluator.Evaluate(graph, request, CancellationToken.None)!.Assessment!;
            OperationalContinuityContext context = new(
                scope, source, request.ServiceId, request.Environment, request.FromUtc, request.ToUtc);
            OperationalContinuityReceipt receipt = new(
                context,
                now.AddMinutes(-2),
                now.AddMinutes(2),
                true,
                [
                    new("orders", OperationalAvailability.Available, "observed-orders"),
                    new("workload-identity", OperationalAvailability.Available, "observed-workload-identity"),
                    new("private-link", OperationalAvailability.Available, "observed-private-link"),
                ],
                [
                    new("orders", "data-route",
                    [
                        new(identityEdge, "orders", "workload-identity", OperationalContinuityChangeKind.IdentityGrant, revoke.ControlId, false),
                        new(networkEdge, "orders", "private-link", OperationalContinuityChangeKind.SharedNetworkDependency, remove.ControlId, false),
                    ],
                    true, true, true, "route-alternatives"),
                ],
                new OperationalContinuityObjective(1, 300, "objective-ticket"));

            return new(graph, request, coverage, receipt, null, null, revoke, remove);
        }

        public static ContinuityHarness CheckoutServiceCycle(DateTimeOffset now)
        {
            OperationalDependencyScope scope = new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
            OperationalDependencySnapshot source = new(
                OperationalDependencySource.AzureInventory,
                Guid.NewGuid(),
                "1",
                now.AddMinutes(-3).UtcDateTime);
            const string identityEdge = "identity-edge";
            const string networkEdge = "network-edge";
            const string serviceEdge = "service-edge";
            const string cycleEdge = "cycle";
            OperationalContinuityChange remove = new(
                OperationalContinuityChangeKind.SharedNetworkDependency, "orders", networkEdge, "link-private");
            OperationalDependencyGraph graph = new(scope, source,
            [
                new("checkout", "Checkout", OperationalDependencyNodeKind.BusinessService, OperationalDependencyCriticality.Critical),
                new("orders", "Orders", OperationalDependencyNodeKind.Application, OperationalDependencyCriticality.Critical),
                new("workload-identity", "Workload identity", OperationalDependencyNodeKind.Identity, OperationalDependencyCriticality.Standard),
                new("private-link", "Private link", OperationalDependencyNodeKind.Network, OperationalDependencyCriticality.Standard),
            ],
            [
                Edge(source, "orders", "workload-identity", OperationalDependencyKind.Identity, identityEdge),
                Edge(source, "orders", "private-link", OperationalDependencyKind.NetworkAttachment, networkEdge),
                Edge(source, "checkout", "orders", OperationalDependencyKind.Service, serviceEdge),
                Edge(source, "orders", "checkout", OperationalDependencyKind.Service, cycleEdge),
            ]);
            OperationalDependencyCoverageRequest request = OperationalDependencyCoverageRequest.TryCreate(
                "checkout", "production", now.AddMinutes(-5), now, null)!;
            OperationalDependencyCoverageAssessment coverage =
                OperationalDependencyCoverageEvaluator.Evaluate(graph, request, CancellationToken.None)!.Assessment!;
            OperationalContinuityContext context = new(
                scope, source, request.ServiceId, request.Environment, request.FromUtc, request.ToUtc);
            OperationalContinuityReceipt receipt = new(
                context,
                now.AddMinutes(-2),
                now.AddMinutes(2),
                true,
                graph.Nodes.Select(node => new OperationalContinuityNodeObservation(
                    node.Id,
                    OperationalAvailability.Available,
                    "observed-" + node.Id)).ToArray(),
                [
                    new("orders", "data-route",
                    [
                        new(identityEdge, "orders", "workload-identity", OperationalContinuityChangeKind.IdentityGrant, "grant-accounts-read", false),
                        new(networkEdge, "orders", "private-link", OperationalContinuityChangeKind.SharedNetworkDependency, remove.ControlId, false),
                    ],
                    true, true, true, "route-alternatives"),
                    new("checkout", "service", [new(serviceEdge, "checkout", "orders", null, null, false)],
                        true, false, false, "checkout-requires-orders"),
                    new("orders", "cycle", [new(cycleEdge, "orders", "checkout", null, null, false)],
                        true, false, false, "cycle-observation"),
                ],
                new OperationalContinuityObjective(1, 300, "objective-ticket"));

            return new(graph, request, coverage, receipt, null, null, null, remove);
        }

        private static OperationalDependencyEdge Edge(
            OperationalDependencySnapshot source,
            string from,
            string to,
            OperationalDependencyKind kind,
            string recordId) =>
            new(from, to, kind, new(), new OperationalDependencyEvidence(
                source, recordId, kind.ToString(), ProvenanceKind.ObservedFact, null));
    }

    private static string FindFixture()
    {
        for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            string path = Path.Combine(dir.FullName, "tests", "assurance", "fnd119", "continuity-oracle-cases.json");

            if (File.Exists(path))
            {
                return path;
            }
        }

        throw new FileNotFoundException("FND-119 continuity oracle fixture is absent.");
    }

    private static string FindPreviewFixture()
    {
        for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            string path = Path.Combine(dir.FullName, "tests", "assurance", "fnd119", "continuity-preview-oracle-cases.json");

            if (File.Exists(path))
            {
                return path;
            }
        }

        throw new FileNotFoundException("FND-119 continuity preview oracle fixture is absent.");
    }

    private sealed class RecipeSource(OperationalContinuityScenarioPackage? package) : IOperationalContinuityEvidenceSource
    {
        public Task<OperationalContinuityScenarioPackage?> ReadAsync(
            OperationalContinuityContext context,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(package);
        }
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}