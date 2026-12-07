using System.Text.Json;

using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Application.OperationalDependencies;

using static ArchLucid.Application.InfraEvidence.RemediationPortfolio.PortfolioUncertainty;
using static ArchLucid.Application.Tests.InfraEvidence.RemediationPortfolioOptimizationTests;

namespace ArchLucid.Application.Tests.InfraEvidence;

/// <summary>
/// FND-121 JSON oracle harness: independently authored cases replayed against <see cref="BoundedRemediationPortfolioOptimizer.OptimizeUnderUncertainty"/>.
/// </summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class Fnd121UncertaintyOracleHarnessTests
{
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Pinned_uncertainty_oracle_matches_optimizer_for_all_independent_cases()
    {
        using JsonDocument document = AssuranceFixtureReader.ReadJson("fnd121", "uncertainty-oracle-cases.json");
        Assert.Equal(1, document.RootElement.GetProperty("schemaVersion").GetInt32());

        foreach (JsonElement oracle in document.RootElement.GetProperty("cases").EnumerateArray())
        {
            string id = oracle.GetProperty("id").GetString()!;
            Result result = EvaluateOracleCase(oracle);

            JsonElement expect = oracle.GetProperty("expect");
            Assert.Equal(Enum.Parse<Verdict>(expect.GetProperty("verdict").GetString()!), result.Verdict);
            Assert.Equal(expect.GetProperty("authorizesExecution").GetBoolean(), result.AuthorizesExecution);
            Assert.Equal(expect.GetProperty("searchComplete").GetBoolean(), result.SearchComplete);

            string[] recommended = result.Recommended?.Portfolio.Plan.SelectedActionIds.ToArray() ?? [];
            if (expect.TryGetProperty("recommendedActionIds", out JsonElement expectedIds))
            {
                string[] expectedActionIds = expectedIds.EnumerateArray().Select(x => x.GetString()!).ToArray();
                Assert.Equal(expectedActionIds, recommended);
            }

            if (expect.TryGetProperty("recommendedActionIdsCount", out JsonElement expectedCount))
                Assert.Equal(expectedCount.GetInt32(), recommended.Length);

            Assert.False(result.AuthorizesExecution, $"Case '{id}' must remain advisory-only.");
        }
    }

    private static Result EvaluateOracleCase(JsonElement oracle)
    {
        JsonElement planning = oracle.GetProperty("planning");
        JsonElement rollout = oracle.GetProperty("rollout");
        JsonElement scenario = rollout.GetProperty("scenario");
        JsonElement stage = rollout.GetProperty("stage");

        var f = FixtureForAB(planning.GetProperty("disruptionLimit").GetInt64());
        ServiceEvidence[] serviceRows = scenario.GetProperty("services").EnumerateArray()
            .Select(OracleServiceRow)
            .ToArray();
        Outage[] outages = scenario.TryGetProperty("outages", out JsonElement outageRows)
            ? outageRows.EnumerateArray().Select(OracleOutageRow).ToArray()
            : [];
        Gap[] gaps = scenario.TryGetProperty("gaps", out JsonElement gapRows)
            ? gapRows.EnumerateArray()
                .Select(row => new Gap(
                    row.GetProperty("actionIds").EnumerateArray().Select(x => x.GetString()!).ToArray(),
                    row.GetProperty("requiredDiscovery").GetString()!))
                .ToArray()
            : [];

        var world = new Scenario(
            scenario.GetProperty("id").GetString()!,
            scenario.GetProperty("reviewId").GetString()!,
            serviceRows,
            outages,
            gaps);
        var full = new Rollout(
            rollout.GetProperty("id").GetString()!,
            RolloutKind.Full,
            [new("deploy",
                Window(stage.GetProperty("fromSeconds").GetInt32(), stage.GetProperty("toSeconds").GetInt32()),
                stage.GetProperty("actionIds").EnumerateArray().Select(x => x.GetString()!).ToArray())],
            [],
            [world]);

        Service[] policies = rollout.TryGetProperty("servicePolicies", out JsonElement policyRows)
            ? policyRows.EnumerateArray()
                .Select(row => ServiceFor(f, row.GetProperty("serviceId").GetString()!,
                    row.GetProperty("maxCriticalOutages").GetInt32()))
                .ToArray()
            : [ServiceFor(f, "shared", 2)];

        long? tighter = planning.TryGetProperty("tighterDisruptionLimit", out JsonElement tighterLimit)
            ? tighterLimit.GetInt64()
            : null;
        var baseRequest = Create(f, [full], tighter: tighter, policies: policies);
        var request = baseRequest with
        {
            Planning = baseRequest.Planning with
            {
                MandatoryActionIds = planning.TryGetProperty("mandatoryActionIds", out JsonElement mandatory)
                    ? mandatory.EnumerateArray().Select(x => x.GetString()!).ToArray()
                    : baseRequest.Planning.MandatoryActionIds,
                Limits = baseRequest.Planning.Limits with
                {
                    Disruption = planning.GetProperty("disruptionLimit").GetInt64(),
                },
                Search = planning.TryGetProperty("searchMaxNodes", out JsonElement maxNodes)
                    ? new PortfolioSearchLimits(
                        maxNodes.GetInt32(),
                        planning.GetProperty("searchMaxBaselineEvaluations").GetInt32(),
                        TimeSpan.FromSeconds(planning.GetProperty("searchMaxSeconds").GetInt32()))
                    : baseRequest.Planning.Search,
            },
        };

        using CancellationTokenSource cancelled = new();
        if (planning.TryGetProperty("cancelBeforeSolve", out JsonElement stop) && stop.GetBoolean())
            cancelled.Cancel();

        return Run(f, request, cancelled.Token);
    }

    private static Fixture FixtureForAB(long disruption = 10) => new([new("A"), new("B")],
        [new("first", 10, [["A"]]), new("second", 7, [["B"]])], disruption: disruption);

    private static Service ServiceFor(Fixture f, string id, int outageLimit = 1, OperationalSafetyPolicy? settings = null)
    {
        var scope = f.Pin.Binding.Scope.Project;
        OperationalDependencyScope project = new(scope.TenantId, scope.WorkspaceId, scope.ProjectId);
        return new(id, true, OperationalSafetyPolicyRules.Resolve(project, id, null,
            new(new Guid("490d24ea-a64d-4c78-bad3-120000000001"), settings ?? new(MaximumCriticalOutages: outageLimit))));
    }

    private static Scenario World(ServiceEvidence[] rows, Outage[]? outages = null, Gap[]? gaps = null) =>
        new("baseline-world", "independent-continuity-review", rows, outages ?? [], gaps ?? []);

    private static Rollout Full(Scenario scenario, string[]? actions = null) =>
        new("full", RolloutKind.Full, [new("deploy", Window(0, 600), actions ?? ["A", "B"])], [], [scenario]);

    private static OperationalPolicyWindow Window(int from, int to) => new(Start.AddSeconds(from), Start.AddSeconds(to));

    private static Outage Out(string service, int from, int to, string[] trigger) =>
        new(service, Window(from, to), trigger, PortfolioEstimateKind.ReviewedEstimate, "outage-envelope-evidence");

    private static ServiceEvidence Evidence(string stage, string service, string[] reviewed, bool? rollback = true, int? availability = null) =>
        new(stage, service, reviewed, "independent-stage-evidence", availability, null, null, rollback);

    private static Request Create(Fixture f, Rollout[] rollouts, long? tighter = null, Service[]? policies = null) =>
        new(f.Request, new(policies ?? [ServiceFor(f, "shared")], rollouts), 32, tighter);

    private static Result Run(Fixture f, Request request, CancellationToken token = default) =>
        new BoundedRemediationPortfolioOptimizer(new TestClock()).OptimizeUnderUncertainty(
            Assert.IsType<Pin>(PinReviewedInput(f.Graph, request)), f.Graph, request, token);

    private static ServiceEvidence OracleServiceRow(JsonElement row) => new(
        row.GetProperty("stageId").GetString()!,
        row.GetProperty("serviceId").GetString()!,
        row.GetProperty("reviewedActionIds").EnumerateArray().Select(x => x.GetString()!).ToArray(),
        row.GetProperty("basisId").GetString()!,
        row.TryGetProperty("availability", out JsonElement availability) ? availability.GetInt32() : null,
        null,
        null,
        row.TryGetProperty("rollback", out JsonElement rollback) && rollback.ValueKind != JsonValueKind.Null
            ? rollback.GetBoolean() : null);

    private static Outage OracleOutageRow(JsonElement row) => new(
        row.GetProperty("serviceId").GetString()!,
        Window(row.GetProperty("fromSeconds").GetInt32(), row.GetProperty("toSeconds").GetInt32()),
        row.GetProperty("triggerActionIds").EnumerateArray().Select(x => x.GetString()!).ToArray(),
        PortfolioEstimateKind.ReviewedEstimate,
        row.GetProperty("basisId").GetString()!);
}