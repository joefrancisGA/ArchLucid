using System.Text.Json;

using ArchLucid.Application.OperationalDependencies;

namespace ArchLucid.Application.Tests.OperationalDependencies;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class OperationalSafetyPolicyRulesTests
{
    private static readonly DateTimeOffset At = new(2026, 11, 18, 0, 0, 0, TimeSpan.Zero);
    private static readonly OperationalDependencyScope Scope = new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
    private static readonly OperationalContinuityContext Context = new(
        Scope, new(OperationalDependencySource.ArchitectureGraph, Guid.NewGuid(), "1", At.UtcDateTime),
        "svc", "staging", At, At.AddHours(1));

    [Fact]
    public void Missing_limit_stays_unknown_and_explicit_zero_rejects_the_same_modeled_outage()
    {
        var baseline = OperationalSafetyPolicyRules.Resolve(Scope, "svc", null, null);
        var outage = Scenario("Critical", "new-modeled-outage", 1, 1);
        var without = OperationalSafetyPolicyEvaluator.Evaluate(baseline, Context, outage, true);
        Assert.Equal(OperationalSafetyVerdict.InsufficientEvidence, without.Verdict);
        Assert.Equal("no-outage-objective-configured", Rule(without, "critical-service-outages").Reason);

        var strict = OperationalSafetyPolicyRules.Resolve(Scope, "svc", Layer(new(MaximumCriticalOutages: 0)), null);
        var withLimit = OperationalSafetyPolicyEvaluator.Evaluate(strict, Context, outage, true);
        Assert.Equal(OperationalSafetyVerdict.Infeasible, withLimit.Verdict);
        Assert.False(withLimit.AuthorizesExecution);
        Assert.Equal(OperationalSafetyRuleState.Violated, Rule(withLimit, "critical-service-outages").State);
    }

    [Fact]
    public void A_tenant_classification_counts_the_exact_service_but_does_not_claim_global_completeness()
    {
        var pin = OperationalSafetyPolicyRules.Resolve(Scope, "svc",
            Layer(new(CriticalService: true, MaximumCriticalOutages: 0)), null);
        var outage = Scenario("Unspecified", "new-modeled-outage", 0, 0);
        var result = OperationalSafetyPolicyEvaluator.Evaluate(pin, Context, outage, false);
        Assert.Equal(OperationalSafetyVerdict.Infeasible, result.Verdict);

        var couldBeOut = Scenario("Unspecified", "unknown", 0, 0);
        var uncertain = OperationalSafetyPolicyEvaluator.Evaluate(pin, Context, couldBeOut, false);
        Assert.Equal(OperationalSafetyVerdict.InsufficientEvidence, uncertain.Verdict);
        Assert.Equal(OperationalSafetyRuleState.Unknown, Rule(uncertain, "critical-service-outages").State);
    }

    [Fact]
    public void Exact_service_preferences_apply_but_hard_constraints_cannot_be_loosened()
    {
        var project = Layer(new(true, 0, 9999, 60, [Window(1, 6)], [Window(2, 3)],
            OperationalRiskBand.Low, 3, true, true, true));
        var service = Layer(new(false, 20, 9000, 600, [Window(0, 5)], [Window(4, 5)],
            OperationalRiskBand.High, 1, false, false, false));
        var pin = OperationalSafetyPolicyRules.Resolve(Scope, "svc", project, service);

        Assert.True(pin.Effective.CriticalService);
        Assert.Equal(0, pin.Effective.MaximumCriticalOutages);
        Assert.Equal(9999, pin.Effective.MinimumAvailabilityBasisPoints);
        Assert.Equal(60, pin.Effective.MaximumDowntimeSeconds);
        Assert.Equal(Window(1, 5), Assert.Single(pin.Effective.MaintenanceWindows!));
        Assert.Equal(new[] { Window(2, 3), Window(4, 5) }, pin.Effective.ChangeFreezes);
        Assert.Equal(OperationalRiskBand.Low, pin.Effective.MaximumOperationalRisk);
        Assert.Equal(3, pin.Effective.MinimumAvailableOperators);
        Assert.True(pin.Effective.RequireRollbackEvidence);
        Assert.False(pin.Effective.PreferStaffedWindow);
        Assert.False(pin.Effective.PreferReversibleChange);
        Assert.Equal(project.Revision, pin.ProjectRevision);
        Assert.Equal(service.Revision, pin.ServiceRevision);
    }

    [Fact]
    public void Planning_checks_are_advisory_and_the_observation_window_is_not_a_change_schedule()
    {
        var pin = OperationalSafetyPolicyRules.Resolve(Scope, "svc", Layer(new(MaximumCriticalOutages: 0,
            MinimumAvailabilityBasisPoints: 9999, MaximumDowntimeSeconds: 60, MaintenanceWindows: [Window(2, 6)],
            ChangeFreezes: [Window(4, 5)], MaximumOperationalRisk: OperationalRiskBand.Low,
            MinimumAvailableOperators: 2, RequireRollbackEvidence: true, PreferReversibleChange: true)), null);
        var steady = Scenario("Critical", "available-in-modeled-scope", 0, 0);

        var unavailable = OperationalSafetyPolicyEvaluator.Evaluate(pin, Context, steady, true);
        Assert.Equal(OperationalSafetyRuleState.Unknown, Rule(unavailable, "change-window").State);
        Assert.Equal(OperationalSafetyVerdict.InsufficientEvidence, unavailable.Verdict);

        OperationalSafetyPlanningFacts allowed = new(Window(2, 4), 60, 9999, OperationalRiskBand.Low, 2, true);
        var good = OperationalSafetyPolicyEvaluator.Evaluate(pin, Context, steady, true, allowed);
        Assert.Equal(OperationalSafetyVerdict.WithinModeledConstraints, good.Verdict);
        Assert.False(good.AuthorizesExecution);

        var violation = OperationalSafetyPolicyEvaluator.Evaluate(pin, Context, steady, true, allowed with
        {
            ProposedWindow = Window(3, 5), KnownOperationalRisk = OperationalRiskBand.High,
            AvailableOperators = 1, ModeledAvailabilityBasisPoints = 9998, EstimatedDowntimeSeconds = 61,
            VerifiedRollbackReadiness = false,
        });
        Assert.Equal(OperationalSafetyVerdict.Infeasible, violation.Verdict);
        foreach (string name in new[] { "change-window", "operational-risk", "staffing", "availability", "downtime", "verified-rollback" })
            Assert.Equal(OperationalSafetyRuleState.Violated, Rule(violation, name).State);
        Assert.False(Rule(violation, "prefer-reversible-change").HardConstraint);
    }

    [Fact]
    public void Disjoint_windows_and_a_window_fully_consumed_by_a_freeze_are_infeasible_without_a_proposal()
    {
        var a = Layer(new(MaintenanceWindows: [Window(1, 2)]));
        var b = Layer(new(MaintenanceWindows: [Window(3, 4)]));
        var c = Layer(new(ChangeFreezes: [Window(0, 3)]));
        foreach (var overridePolicy in new[] { b, c })
        {
            var pin = OperationalSafetyPolicyRules.Resolve(Scope, "svc", a, overridePolicy);
            var evaluated = OperationalSafetyPolicyEvaluator.Evaluate(pin, Context, null, false);
            Assert.Equal(OperationalSafetyVerdict.Infeasible, evaluated.Verdict);
            Assert.Equal("no-maintenance-window-outside-change-freezes", Rule(evaluated, "change-window").Reason);
        }
    }

    [Fact]
    public void Unknown_impact_cannot_waive_the_rollback_requirement_and_preferences_do_not_block()
    {
        var pin = OperationalSafetyPolicyRules.Resolve(Scope, "svc",
            Layer(new(MaximumCriticalOutages: 1, RequireRollbackEvidence: false, PreferStaffedWindow: true)), null);
        var refused = OperationalSafetyPolicyEvaluator.Evaluate(pin, Context, null, false,
            new(AvailableOperators: 0, VerifiedRollbackReadiness: false));
        Assert.Equal(OperationalSafetyRuleState.Violated, Rule(refused, "verified-rollback").State);
        Assert.Equal(OperationalSafetyVerdict.Infeasible, refused.Verdict);

        var good = OperationalSafetyPolicyEvaluator.Evaluate(pin, Context, Scenario("Critical", "available-in-modeled-scope", 0, 0),
            true, new(AvailableOperators: 0));
        Assert.Equal(OperationalSafetyRuleState.Violated, Rule(good, "prefer-staffed-window").State);
        Assert.Equal(OperationalSafetyVerdict.WithinModeledConstraints, good.Verdict);
    }

    [Fact]
    public void Pinned_policy_replays_after_an_edit_and_cross_scope_or_tampered_pins_are_not_used()
    {
        var original = OperationalSafetyPolicyRules.Resolve(Scope, "svc", Layer(new(MaximumCriticalOutages: 0)), null);
        var current = OperationalSafetyPolicyRules.Resolve(Scope, "svc", Layer(new(MaximumCriticalOutages: 3)), null);
        var restored = JsonSerializer.Deserialize<PinnedOperationalSafetyPolicy>(JsonSerializer.Serialize(original))!;
        Assert.NotEqual(original.Pin, current.Pin);
        var scenario = Scenario("Critical", "new-modeled-outage", 1, 1);
        Assert.Equal(OperationalSafetyVerdict.Infeasible,
            OperationalSafetyPolicyEvaluator.Evaluate(restored, Context, scenario, true).Verdict);
        Assert.Equal(OperationalSafetyVerdict.WithinModeledConstraints,
            OperationalSafetyPolicyEvaluator.Evaluate(current, Context, scenario, true, new(VerifiedRollbackReadiness: true)).Verdict);

        foreach (var mismatch in new[]
        {
            Context with { Scope = Scope with { TenantId = Guid.NewGuid() } },
            Context with { Scope = Scope with { WorkspaceId = Guid.NewGuid() } },
            Context with { Scope = Scope with { ProjectId = Guid.NewGuid() } },
            Context with { ServiceId = "another-service" },
        })
            Assert.Equal("effective-policy-not-verified-for-scope",
                Assert.Single(OperationalSafetyPolicyEvaluator.Evaluate(original, mismatch, scenario, true).Rules).Reason);

        Assert.False(OperationalSafetyPolicyRules.Matches(original with { Effective = new(MaximumCriticalOutages: 3) }, Context));
    }

    [Fact]
    public void Malformed_signed_planning_facts_fail_closed_validation()
    {
        var valid = new OperationalSafetyPlanningFacts(Window(2, 4), 60, 9999, OperationalRiskBand.Low, 2, true);
        Assert.True(OperationalSafetyPolicyRules.IsValidPlanningFacts(valid));

        Assert.False(OperationalSafetyPolicyRules.IsValidPlanningFacts(valid with { EstimatedDowntimeSeconds = -1 }));
        Assert.False(OperationalSafetyPolicyRules.IsValidPlanningFacts(valid with { ModeledAvailabilityBasisPoints = 10001 }));
        Assert.False(OperationalSafetyPolicyRules.IsValidPlanningFacts(valid with
        {
            ProposedWindow = new(At.AddHours(2).ToOffset(TimeSpan.FromHours(1)), At.AddHours(4)),
        }));
    }

    [Fact]
    public void Invalid_units_windows_and_attempted_custom_nonwaivable_fields_are_rejected()
    {
        var errors = OperationalSafetyPolicyRules.Validate(new(MaximumCriticalOutages: -1, MinimumAvailabilityBasisPoints: 10001,
            MaximumDowntimeSeconds: -1, MinimumAvailableOperators: -1, MaximumOperationalRisk: (OperationalRiskBand)100,
            ChangeFreezes: [Window(1, 3), Window(2, 4)],
            MaintenanceWindows: [new(At.ToOffset(TimeSpan.FromHours(1)), At.AddHours(2))]));
        Assert.Equal(7, errors.Count);
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<OperationalSafetyPolicy>(
            """{"AllowUnreviewedExecution":true}"""));
    }

    private static VersionedOperationalSafetyPolicy Layer(OperationalSafetyPolicy policy) => new(Guid.NewGuid(), policy);

    private static OperationalPolicyWindow Window(int from, int to) => new(At.AddHours(from), At.AddHours(to));

    private static OperationalSafetyRuleResult Rule(OperationalSafetyPolicyAssessment result, string key) =>
        Assert.Single(result.Rules, rule => rule.Rule == key);

    private static OperationalContinuityScenarioResult Scenario(string criticality, string change, int low, int high) =>
        new([], [new("svc", "service", criticality, "available", "unknown", change, null)], low, high, "unknown", "not-pinned");
}
