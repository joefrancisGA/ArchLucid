using System.Text.Json;

using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Application.OperationalDependencies;

using static ArchLucid.Application.InfraEvidence.RemediationPortfolio.PortfolioUncertainty;
using static ArchLucid.Application.Tests.InfraEvidence.RemediationPortfolioOptimizationTests;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class RemediationPortfolioUncertaintyTests
{
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Workbench_projects_a_reviewed_staged_alternative_and_the_modeled_evidence_gap_without_authority()
    {
        var f = new Fixture([new("A"), new("B")], [new("first", 10, [["A"]]), new("second", 7, [["B"]])],
            mandatory: ["A", "B"]);
        var reviewed = World([Evidence("first", "shared", ["A"]), Evidence("second", "shared", ["A", "B"])]);
        var staged = new Rollout("staged", RolloutKind.Staged,
            [new("first", Window(0, 120), ["A"]), new("second", Window(120, 600), ["B"])], [], [reviewed]);
        var unknown = Full(World([Evidence("deploy", "shared", ["A", "B"])],
            gaps: [new(["A", "B"], "verify-shared-failover")]));
        var request = Create(f, [staged, unknown]);
        var pin = Assert.IsType<Pin>(PinReviewedInput(f.Graph, request));
        var scope = f.Pin.Binding.Scope.Project;
        var advisory = RemediationPortfolioWorkbenchAdvisory.Evaluate(scope, pin, f.Graph, request,
            new TestClock(), CancellationToken.None);

        Assert.Equal("feasible_within_modeled_bounds", advisory.Status);
        var alternative = Assert.IsType<RemediationPortfolioStagedAlternative>(advisory.StagedAlternative);
        Assert.Equal("staged", alternative.RolloutId);
        Assert.Equal(["first", "second"], alternative.StageIds);
        Assert.Equal(2, alternative.ActionCount);
        Assert.Contains("verify-shared-failover", advisory.EvidenceGaps);
        Assert.False(advisory.AuthorizesExecution);

        var invalid = RemediationPortfolioWorkbenchAdvisory.Evaluate(scope, pin with { CaptureSha256 = new string('0', 64) },
            f.Graph, request, new TestClock(), CancellationToken.None);
        Assert.Equal("insufficient_evidence", invalid.Status);
        Assert.Null(invalid.StagedAlternative);
        Assert.False(invalid.AuthorizesExecution);
    }

    [Fact]
    public void Overlapping_impacts_on_the_same_service_are_unioned_and_unknown_additive_estimates_are_not_used()
    {
        var f = FixtureForAB(disruption: 2);
        var rollout = Full(World([Evidence("deploy", "shared", ["A", "B"])],
            [Out("shared", 0, 60, ["A"]), Out("shared", 30, 90, ["B"])]));
        var request = Create(f, [rollout], tighter: 1);
        request = request with
        {
            Planning = request.Planning with
            {
                Estimates = request.Planning.Estimates.Select(x => x with { Disruption = new(null, PortfolioEstimateKind.Unknown) }).ToArray(),
            },
        };

        var result = Run(f, request);

        var best = Assert.IsType<Alternative>(result.Recommended);
        Assert.True(result.SearchComplete);
        Assert.False(result.AuthorizesExecution);
        Assert.Equal(["A", "B"], best.Portfolio.Plan.SelectedActionIds);
        Assert.Equal(90, best.WorstCaseServiceSeconds);
        Assert.Equal(2, best.Portfolio.Plan.Usage.Disruption);
        Assert.Equal(1, Assert.Single(best.ScenarioBounds).CriticalOutagesUpperBound);
        Assert.Equal(0, best.DisruptionHeadroomServiceMinutes);
        Assert.Contains(best.Portfolio.BindingConstraints, x => x.Kind == PortfolioPareto.ConstraintKind.Disruption);
        Assert.True(result.TighterBudget!.RecommendationChanged);
        Assert.Equal(["A"], result.TighterBudget.RecommendedActionIds);
        Assert.True(result.Rollouts.Sum(x => x.EvaluatedSearchNodes) + result.TighterBudget.EvaluatedSearchNodes <= request.Planning.Search.MaxSearchNodes);
    }

    [Fact]
    public void Correlated_failure_can_exclude_two_individually_tolerable_actions()
    {
        var f = FixtureForAB();
        var world = World([Evidence("deploy", "shared", ["A", "B"]), Evidence("deploy", "joint", ["A", "B"])],
            [Out("shared", 0, 60, ["A"]), Out("shared", 0, 60, ["B"]), Out("joint", 30, 90, ["A", "B"])]);
        var result = Run(f, Create(f, [Full(world)], policies: [ServiceFor(f, "shared", 1), ServiceFor(f, "joint", 1)]));

        Assert.Equal(Verdict.FeasibleWithinModeledBounds, result.Verdict);
        Assert.All(Assert.Single(result.Rollouts).Alternatives, x => Assert.Single(x.Portfolio.Plan.SelectedActionIds));
        Assert.Contains(Assert.Single(result.Rollouts).Exclusions,
            x => x.Reason == "critical-outage-upper-bound-exceeds-maximum" && x.ActionIds.SequenceEqual(["A", "B"]));
        var best = Assert.IsType<Alternative>(result.Recommended);
        Assert.Contains(best.BindingPolicyConstraints, x => x.Reason == "maximum-critical-outages-binding");
    }

    [Fact]
    public void Missing_joint_or_mandatory_evidence_is_discovery_not_free_disruption_or_proven_infeasibility()
    {
        var f = FixtureForAB();
        var uncertain = World([Evidence("deploy", "shared", ["A", "B"])], gaps: [new(["A", "B"], "verify-shared-failover")]);
        var request = Create(f, [Full(uncertain)]);
        var partial = Run(f, request);
        Assert.Equal(["A"], partial.Recommended!.Portfolio.Plan.SelectedActionIds);
        Assert.Contains(Assert.Single(partial.Rollouts).RequiredDiscovery, x => x.Reason == "verify-shared-failover");

        var mandatory = Run(f, request with { Planning = request.Planning with { MandatoryActionIds = ["A", "B"] } });
        Assert.Equal(Verdict.InsufficientEvidence, mandatory.Verdict);
        Assert.Null(mandatory.Recommended);

        var unpriced = request with
        {
            Planning = request.Planning with
            {
                MandatoryActionIds = ["A"],
                Estimates = request.Planning.Estimates.Select(x => x.ActionId == "A"
                    ? x with { Cost = new(null, PortfolioEstimateKind.Unknown) } : x).ToArray(),
            },
        };
        var missingCost = Run(f, unpriced);
        Assert.Equal(Verdict.InsufficientEvidence, missingCost.Verdict);
        Assert.Contains(Assert.Single(missingCost.Rollouts).RequiredDiscovery, x => x.Reason == "resource_estimate_missing");
    }

    [Fact]
    public void Report_keeps_an_unreviewed_option_out_of_the_recommendation_until_its_disruption_is_bounded()
    {
        var f = new Fixture([new("A"), new("B")], [new("first", 10, [["A"]]), new("second", 10, [["B"]])],
            budget: 1, disruption: 1);
        var unreviewed = World([Evidence("deploy", "shared", ["A"])], [Out("shared", 0, 25, ["A"])],
            [new(["B"], "verify-B-disruption")]);
        var request = Create(f, [Full(unreviewed)]);
        var result = Run(f, request);
        Assert.Equal(["A"], result.Recommended!.Portfolio.Plan.SelectedActionIds);
        Assert.Contains(Assert.Single(result.Rollouts).RequiredDiscovery, row => row.EvidenceGap
            && row.ActionIds.SequenceEqual(["B"]) && row.Reason == "verify-B-disruption");
        string html = PortfolioExplanationView.RenderUncertaintyHtml(result);
        Assert.Contains("Missing disruption evidence does not count as zero.", html);
        Assert.Contains("<strong>Selected actions</strong> A</p>", html);
        Assert.Contains("<strong>Worst modeled disruption (service-seconds)</strong> 25</p>", html);
        Assert.Contains("Evidence needed before comparison", html);
        Assert.Contains("verify-B-disruption", html);
        Assert.DoesNotContain("<strong>Selected actions</strong> B</p>", html);

        // With the same benefit and budget, an independently reviewed smaller disruption bound is fair to compare.
        var reviewed = World([Evidence("deploy", "shared", ["A", "B"])],
            [Out("shared", 0, 25, ["A"]), Out("shared", 0, 5, ["B"])]);
        var comparable = Run(f, Create(f, [Full(reviewed)]));
        Assert.Equal(["B"], comparable.Recommended!.Portfolio.Plan.SelectedActionIds);
        string comparableHtml = PortfolioExplanationView.RenderUncertaintyHtml(comparable);
        Assert.Contains("<strong>Selected actions</strong> B</p>", comparableHtml);
        Assert.Contains("<strong>Worst modeled disruption (service-seconds)</strong> 5</p>", comparableHtml);
        Assert.DoesNotContain("verify-B-disruption", comparableHtml);

        var held = Run(f, request with { Planning = request.Planning with { MandatoryActionIds = ["B"] } });
        Assert.Null(held.Recommended);
        string heldHtml = PortfolioExplanationView.RenderUncertaintyHtml(held);
        Assert.Contains("Insufficient evidence", heldHtml);
        Assert.Contains("<h2>No recommendation</h2>", heldHtml);
    }

    [Fact]
    public void A_freeze_allows_staged_rollout_and_evidence_is_required_for_intermediate_states()
    {
        var f = FixtureForAB();
        var policy = ServiceFor(f, "shared", 1, new(MaximumCriticalOutages: 1,
            ChangeFreezes: [Window(130, 170)], MinimumAvailabilityBasisPoints: 9_900, MaximumDowntimeSeconds: 120));
        var full = Full(World([Evidence("deploy", "shared", ["A", "B"], availability: 9_900)],
            [Out("shared", 90, 200, ["A"])]));
        var staged = new Rollout("staged", RolloutKind.Staged,
            [new("first", Window(0, 120), ["A"]), new("pause", Window(120, 180), []), new("second", Window(180, 600), ["B"])], [],
            [World([Evidence("first", "shared", ["A"], availability: 9_900),
                Evidence("pause", "shared", ["A"], availability: 9_900),
                Evidence("second", "shared", ["A", "B"], availability: 9_900)],
                [Out("shared", 90, 200, ["A"])])]);
        var request = Create(f, [full, staged], policies: [policy]);

        var outcome = Run(f, request);

        Assert.Equal("staged", outcome.Recommended!.RolloutId);
        Assert.Equal(["A", "B"], outcome.Recommended.Portfolio.Plan.SelectedActionIds);
        Assert.Equal([30L, 60L, 20L], Assert.Single(outcome.Recommended.ScenarioBounds).Stages.Select(x => x.ServiceSecondsUpperBound));
        var fullResult = outcome.Rollouts.Single(x => x.RolloutId == "full");
        Assert.Equal(Verdict.Infeasible, fullResult.Verdict);
        Assert.Contains(fullResult.Exclusions, x => x.Reason == "stage-outside-maintenance-or-overlaps-freeze");

        var scenario = staged.Scenarios[0];
        var missing = staged with { Scenarios = [scenario with { Services = scenario.Services.Where(x => x.StageId != "pause").ToArray() }] };
        var incomplete = Run(f, Create(f, [full, missing], policies: [policy]));
        Assert.DoesNotContain("A", incomplete.Recommended!.Portfolio.Plan.SelectedActionIds);
        Assert.Contains(incomplete.Rollouts.Single(x => x.RolloutId == "staged").RequiredDiscovery,
            x => x.StageId == "pause" && x.Reason == "review-service-impact-at-intermediate-stage");
    }

    [Fact]
    public void Compensator_must_be_selected_and_cannot_displace_a_mandatory_action_or_waive_rollback()
    {
        var f = new Fixture([new("A"), new("B"), new("C")],
            [new("first", 10, [["A"]]), new("second", 20, [["B"]])], mandatory: ["A", "B"]);
        var normal = new Rollout("full", RolloutKind.Full, [new("deploy", Window(0, 600), ["A", "B", "C"])], [],
            [World([Evidence("deploy", "shared", ["A", "B", "C"], rollback: null)], [Out("shared", 0, 60, ["A", "B"])])]);
        var compensating = normal with
        {
            Id = "compensated", Kind = RolloutKind.Compensating, RequiredActionIds = ["C"],
            Scenarios = [World([Evidence("deploy", "shared", ["A", "B", "C"])], [Out("shared", 0, 20, ["A", "B"])])],
        };
        var result = Run(f, Create(f, [normal, compensating]));

        Assert.Equal("compensated", result.Recommended!.RolloutId);
        Assert.Equal(["A", "B", "C"], result.Recommended.Portfolio.Plan.SelectedActionIds);
        var rejected = result.Rollouts.Single(x => x.RolloutId == "full");
        Assert.Equal(Verdict.InsufficientEvidence, rejected.Verdict);
        Assert.Contains(rejected.RequiredDiscovery, x => x.Reason == "verify-rollback-for-modeled-disruption");
    }

    [Fact]
    public void Later_prerequisite_violates_staged_order_and_preferences_never_waive_hard_gates()
    {
        var f = new Fixture([new("A"), new("B")], [new("benefit", 10, [["A"]])],
            [new("A", "B", PortfolioRelationship.Requires)], mandatory: ["A"]);
        var policy = ServiceFor(f, "shared", settings: new(MaximumCriticalOutages: 1, PreferStaffedWindow: true, PreferReversibleChange: true));
        var good = Full(World([Evidence("deploy", "shared", ["A", "B"], rollback: null)]));
        var wrong = new Rollout("wrong", RolloutKind.Staged, [new("first", Window(0, 120), ["A"]), new("second", Window(120, 600), ["B"])], [],
            [World([Evidence("first", "shared", ["A"]), Evidence("second", "shared", ["B"])])]);

        var result = Run(f, Create(f, [wrong, good], policies: [policy]));

        Assert.Equal(["A", "B"], result.Recommended!.Portfolio.Plan.SelectedActionIds);
        Assert.Contains(result.Recommended.Preferences, x => x.Reason == "prefer-reversible-change-unknown");
        Assert.Contains(result.Recommended.Preferences, x => x.Reason == "prefer-staffed-window-unknown");
        Assert.Contains(result.Rollouts.Single(x => x.RolloutId == "wrong").Exclusions, x => x.Reason == "prerequisite-scheduled-after-dependent");
    }

    [Fact]
    public void Pinned_downtime_risk_staffing_and_rollback_limits_cannot_be_waived_by_plan_limits()
    {
        var f = FixtureForAB();
        var policy = ServiceFor(f, "shared", settings: new(MaximumCriticalOutages: 1, MaximumDowntimeSeconds: 75,
            MaximumOperationalRisk: OperationalRiskBand.Moderate, MinimumAvailableOperators: 2, RequireRollbackEvidence: true));
        var row = Evidence("deploy", "shared", ["A", "B"]) with
        {
            MinimumAvailableOperators = 2,
            MaximumOperationalRisk = OperationalRiskBand.Moderate,
        };
        var within = Create(f, [Full(World([row], [Out("shared", 0, 75, ["A"])]))], policies: [policy]);
        within = within with { Planning = within.Planning with { MandatoryActionIds = ["A"] } };

        var result = Run(f, within);
        var plan = Assert.IsType<Alternative>(result.Recommended);
        Assert.Contains(plan.BindingPolicyConstraints, x => x.Reason == "maximum-service-downtime-binding");
        Assert.Contains(plan.BindingPolicyConstraints, x => x.Reason == "minimum-available-operators-binding");
        Assert.Contains(plan.BindingPolicyConstraints, x => x.Reason == "maximum-operational-risk-binding");

        var longOutage = within with { Capture = new([policy], [Full(World([row], [Out("shared", 0, 76, ["A"])]))]) };
        var violated = Run(f, longOutage);
        Assert.Equal(Verdict.Infeasible, violated.Verdict);
        Assert.Contains(Assert.Single(violated.Rollouts).Exclusions, x => x.Reason == "service-downtime-upper-bound-exceeds-maximum");

        var unknown = within with { Capture = new([policy], [Full(World([row with { MinimumAvailableOperators = null }]))]) };
        var pending = Run(f, unknown);
        Assert.Equal(Verdict.InsufficientEvidence, pending.Verdict);
        Assert.Contains(Assert.Single(pending.Rollouts).RequiredDiscovery, x => x.Reason == "establish-stage-staffing");

        var rollbackFailure = within with { Capture = new([policy], [Full(World([row with { VerifiedRollbackReadiness = false }]))]) };
        Assert.Equal(Verdict.Infeasible, Run(f, rollbackFailure).Verdict);
    }

    [Fact]
    public void Capture_scope_policy_candidate_and_sensitivity_tampering_fail_closed()
    {
        var f = FixtureForAB();
        var request = Create(f, [Full(World([Evidence("deploy", "shared", ["A", "B"])]))]);
        var pin = Assert.IsType<Pin>(PinReviewedInput(f.Graph, request));
        var changedScenario = Full(World([Evidence("deploy", "shared", ["A", "B"])], [Out("shared", 0, 60, ["A"])]));
        var originalPolicy = request.Capture.Services[0];
        var forged = originalPolicy with { Policy = originalPolicy.Policy with { Effective = new(MaximumCriticalOutages: 999) } };
        var wrongScope = originalPolicy with { Policy = ServiceFor(FixtureForAB(), "shared").Policy };
        var solver = new BoundedRemediationPortfolioOptimizer(new TestClock());
        foreach (var attempt in new[]
        {
            request with { TighterDisruptionLimit = 0 },
            request with { Capture = request.Capture with { Rollouts = [changedScenario] } },
            request with { Capture = request.Capture with { Services = [forged] } },
            request with { Capture = request.Capture with { Services = [wrongScope] } },
            request with { Planning = request.Planning with { MandatoryActionIds = ["B"] } },
        })
        {
            var invalid = solver.OptimizeUnderUncertainty(pin, f.Graph, attempt);
            Assert.Equal(Verdict.InvalidInput, invalid.Verdict);
            Assert.Null(invalid.Recommended);
            Assert.Null(invalid.InputSha256);
        }
    }

    [Fact]
    public void Pinned_oracle_matches_optimizer_for_conjunctive_mandatory_search_interrupted()
    {
        using JsonDocument document = ReadFnd121("uncertainty-oracle-cases.json");
        JsonElement oracle = document.RootElement.GetProperty("cases").EnumerateArray()
            .Single(row => row.GetProperty("id").GetString() == "conjunctive-mandatory-search-interrupted");
        JsonElement expect = oracle.GetProperty("expect");
        JsonElement planning = oracle.GetProperty("planning");
        JsonElement rollout = oracle.GetProperty("rollout");

        var f = FixtureForAB();
        JsonElement scenario = rollout.GetProperty("scenario");
        JsonElement stage = rollout.GetProperty("stage");
        var world = new Scenario(
            scenario.GetProperty("id").GetString()!,
            scenario.GetProperty("reviewId").GetString()!,
            [OracleServiceRow(scenario.GetProperty("services")[0])],
            [OracleOutageRow(scenario.GetProperty("outages")[0])],
            []);
        var full = new Rollout(
            rollout.GetProperty("id").GetString()!,
            RolloutKind.Full,
            [new("deploy",
                Window(stage.GetProperty("fromSeconds").GetInt32(), stage.GetProperty("toSeconds").GetInt32()),
                stage.GetProperty("actionIds").EnumerateArray().Select(x => x.GetString()!).ToArray())],
            [],
            [world]);
        var baseRequest = Create(f, [full], policies: [ServiceFor(f, "shared", 2)]);
        var request = baseRequest with
        {
            Planning = baseRequest.Planning with
            {
                MandatoryActionIds = planning.GetProperty("mandatoryActionIds").EnumerateArray()
                    .Select(x => x.GetString()!).ToArray(),
                Limits = baseRequest.Planning.Limits with
                {
                    Disruption = planning.GetProperty("disruptionLimit").GetInt64(),
                },
            },
        };

        using CancellationTokenSource cancelled = new();
        if (planning.TryGetProperty("cancelBeforeSolve", out var stop) && stop.GetBoolean())
            cancelled.Cancel();
        var result = Run(f, request, cancelled.Token);

        Assert.Equal(Enum.Parse<Verdict>(expect.GetProperty("verdict").GetString()!), result.Verdict);
        Assert.False(result.AuthorizesExecution);
        Assert.False(result.SearchComplete);
        Assert.Null(result.Recommended);
        Assert.Empty(expect.GetProperty("recommendedActionIds").EnumerateArray());
    }

    [Fact]
    public void Search_limits_return_only_validated_incumbents_and_never_claim_complete_sensitivity()
    {
        var f = FixtureForAB();
        var request = Create(f, [Full(World([Evidence("deploy", "shared", ["A", "B"])]))], tighter: 1);
        request = request with { Planning = request.Planning with { Search = new(1, 1, TimeSpan.FromSeconds(1)) } };

        var cutoff = Run(f, request);
        Assert.False(cutoff.SearchComplete);
        Assert.Equal(Verdict.SearchInterrupted, cutoff.Verdict);
        Assert.Null(cutoff.TighterBudget!.RecommendationChanged);
        Assert.True(cutoff.Rollouts.Sum(x => x.EvaluatedSearchNodes) + cutoff.TighterBudget.EvaluatedSearchNodes <= 1);
        Assert.Equal(PortfolioPareto.Status.WorkLimit, Assert.Single(cutoff.Rollouts).SearchStatus);
        Assert.Empty(Assert.Single(cutoff.Rollouts).Alternatives);

        var timed = new BoundedRemediationPortfolioOptimizer(new TestClock(tickStep: TimeSpan.TicksPerSecond))
            .OptimizeUnderUncertainty(PinReviewedInput(f.Graph, request)!, f.Graph, request);
        Assert.Equal(PortfolioPareto.Status.TimeLimit, Assert.Single(timed.Rollouts).SearchStatus);
        using CancellationTokenSource cancel = new();
        cancel.Cancel();
        var cancelled = Run(f, request, cancel.Token);
        Assert.False(cancelled.SearchComplete);
        Assert.Null(cancelled.Recommended);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void Pareto_matches_independent_second_by_second_exhaustive_oracle(int cap)
    {
        var f = new Fixture([new("A", 1), new("B", 2), new("C", 3), new("D", 1)],
            [new("a", 6, [["A"]]), new("b", 7, [["B"]]), new("c", 10, [["C"]]), new("d", 2, [["D"]])],
            budget: 5, disruption: cap);
        string[] actions = ["A", "B", "C", "D"];
        int[] weights = [6, 7, 10, 2];
        int[] cost = [1, 2, 3, 1];
        ServiceEvidence[] evidence = [Evidence("deploy", "shared", actions), Evidence("deploy", "joint", actions)];
        Outage[] outages = [Out("shared", 0, 50, ["A"]), Out("shared", 25, 60, ["B"]), Out("joint", 45, 120, ["A", "B"]),
            Out("joint", 55, 95, ["C"]), Out("shared", 90, 120, ["D"])];
        Outage[] network = [Out("shared", 0, 40, ["A"]), Out("joint", 0, 70, ["B"]), Out("joint", 30, 50, ["C"]),
            Out("shared", 40, 110, ["B", "D"])];
        var rollout = Full(World(evidence, outages), actions) with { Scenarios = [World(evidence, outages), World(evidence, network) with { Id = "network" }] };
        var result = Run(f, Create(f, [rollout], policies: [ServiceFor(f, "shared", 2), ServiceFor(f, "joint", 2)]));

        List<(long Points, long Cost, long Seconds)> all = [];
        for (int mask = 0; mask < 1 << actions.Length; mask++)
        {
            var selected = actions.Where((_, i) => (mask & (1 << i)) != 0).ToHashSet(StringComparer.Ordinal);
            int money = cost.Where((_, i) => selected.Contains(actions[i])).Sum();
            int seconds = new[] { outages, network }.Max(world =>
            {
                HashSet<(string, int)> affected = [];
                foreach (var row in world.Where(x => x.AllActionIds.All(selected.Contains)))
                {
                    for (int s = (int)(row.Envelope.FromUtc - Start).TotalSeconds; s < (row.Envelope.ToUtc - Start).TotalSeconds; s++)
                        affected.Add((row.ServiceId, s));
                }

                return affected.Count;
            });
            if (money <= 5 && seconds <= cap * 60)
                all.Add((weights.Where((_, i) => selected.Contains(actions[i])).Sum(), money, seconds));
        }

        var expected = all.Distinct().Where(a => a.Points > 0 && !all.Any(b => b != a &&
            b.Points >= a.Points && b.Cost <= a.Cost && b.Seconds <= a.Seconds))
            .OrderByDescending(x => x.Points).ThenBy(x => x.Cost).ThenBy(x => x.Seconds).ToArray();
        var actual = Assert.Single(result.Rollouts).Alternatives.Select(row =>
            (row.Portfolio.Plan.ModeledCoveragePoints, row.Portfolio.Plan.Usage.Cost, row.WorstCaseServiceSeconds)).ToArray();
        Assert.True(result.SearchComplete);
        Assert.Equal(expected, actual);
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
        row.TryGetProperty("availability", out var availability) ? availability.GetInt32() : null,
        null,
        null,
        row.TryGetProperty("rollback", out var rollback) && rollback.ValueKind != JsonValueKind.Null
            ? rollback.GetBoolean() : null);

    private static Outage OracleOutageRow(JsonElement row) => new(
        row.GetProperty("serviceId").GetString()!,
        Window(row.GetProperty("fromSeconds").GetInt32(), row.GetProperty("toSeconds").GetInt32()),
        row.GetProperty("triggerActionIds").EnumerateArray().Select(x => x.GetString()!).ToArray(),
        PortfolioEstimateKind.ReviewedEstimate,
        row.GetProperty("basisId").GetString()!);

    private static JsonDocument ReadFnd121(string filename)
    {
        for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            string file = Path.Combine(dir.FullName, "tests", "assurance", "fnd121", filename);
            if (File.Exists(file))
                return JsonDocument.Parse(File.ReadAllBytes(file));
        }

        throw new FileNotFoundException("FND-121 uncertainty oracle fixture was not found.", filename);
    }
}
