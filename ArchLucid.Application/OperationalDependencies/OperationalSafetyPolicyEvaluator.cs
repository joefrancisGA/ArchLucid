namespace ArchLucid.Application.OperationalDependencies;

/// <summary>Optional, independently established planning facts. Never inferred from the observation window.</summary>
public sealed record OperationalSafetyPlanningFacts(
    OperationalPolicyWindow? ProposedWindow = null,
    int? EstimatedDowntimeSeconds = null,
    int? ModeledAvailabilityBasisPoints = null,
    OperationalRiskBand? KnownOperationalRisk = null,
    int? AvailableOperators = null,
    bool? VerifiedRollbackReadiness = null);

public enum OperationalSafetyVerdict { InsufficientEvidence, Infeasible, WithinModeledConstraints }

public enum OperationalSafetyRuleState { Unconfigured, Unknown, Satisfied, Violated }

public sealed record OperationalSafetyRuleResult(string Rule, bool HardConstraint, OperationalSafetyRuleState State, string Reason);

public sealed record OperationalSafetyPolicyAssessment(
    OperationalSafetyVerdict Verdict, IReadOnlyList<OperationalSafetyRuleResult> Rules)
{
    public bool AuthorizesExecution => false;
}

public static class OperationalSafetyPolicyEvaluator
{
    public static OperationalSafetyPolicyAssessment Evaluate(
        PinnedOperationalSafetyPolicy pin, OperationalContinuityContext expectedContext,
        OperationalContinuityScenarioResult? scenario, bool modeledScopeComplete,
        OperationalSafetyPlanningFacts? facts = null)
    {
        if (!OperationalSafetyPolicyRules.Matches(pin, expectedContext) || pin.UnavailableReason is not null)
            return new(OperationalSafetyVerdict.InsufficientEvidence,
                [new("policy-pin", true, OperationalSafetyRuleState.Unknown, "effective-policy-not-verified-for-scope")]);

        OperationalSafetyPolicy policy = pin.Effective;
        List<OperationalSafetyRuleResult> rules = [];
        rules.Add(EvaluateOutageLimit(policy, pin.ServiceId, scenario, modeledScopeComplete));
        bool modeledOutageOrUncertainty = !modeledScopeComplete || scenario is null
            || scenario.Services.Any(row => row.Change.ToString() is "new-modeled-outage" or "unknown")
            || facts?.KnownOperationalRisk is OperationalRiskBand.High or OperationalRiskBand.Critical;
        rules.AddRange(PlanningRules(policy, facts, modeledOutageOrUncertainty));

        OperationalSafetyVerdict verdict = rules.Any(rule => rule.HardConstraint && rule.State == OperationalSafetyRuleState.Violated)
            ? OperationalSafetyVerdict.Infeasible
            : rules.Any(rule => rule.HardConstraint && rule.State == OperationalSafetyRuleState.Unknown)
                || rules.All(rule => !rule.HardConstraint || rule.State == OperationalSafetyRuleState.Unconfigured)
                ? OperationalSafetyVerdict.InsufficientEvidence
                : OperationalSafetyVerdict.WithinModeledConstraints;
        return new(verdict, rules.AsReadOnly());
    }

    internal static IReadOnlyList<OperationalSafetyRuleResult> PlanningRules(OperationalSafetyPolicy policy,
        OperationalSafetyPlanningFacts? facts, bool modeledOutageOrUncertainty)
    {
        List<OperationalSafetyRuleResult> rules = [];
        rules.Add(CheckNumber("availability", policy.MinimumAvailabilityBasisPoints, facts?.ModeledAvailabilityBasisPoints, 10_000,
            (actual, configured) => actual >= configured));
        rules.Add(CheckNumber("downtime", policy.MaximumDowntimeSeconds, facts?.EstimatedDowntimeSeconds, int.MaxValue,
            (actual, configured) => actual <= configured));
        rules.Add(CheckNumber("staffing", policy.MinimumAvailableOperators, facts?.AvailableOperators, int.MaxValue,
            (actual, configured) => actual >= configured));
        rules.Add(CheckNumber("operational-risk", (int?)policy.MaximumOperationalRisk, (int?)facts?.KnownOperationalRisk,
            (int)OperationalRiskBand.Critical, (actual, configured) => actual <= configured));
        rules.Add(EvaluateSchedule(policy, facts?.ProposedWindow));
        rules.Add(CheckPreference("prefer-staffed-window", policy.PreferStaffedWindow, facts?.AvailableOperators is int staff && staff >= 0
            ? staff > 0 : null));
        rules.Add(CheckPreference("prefer-reversible-change", policy.PreferReversibleChange, facts?.VerifiedRollbackReadiness));

        // Tenant settings can require rollback for more scenarios, but cannot waive this baseline obligation.
        bool requiresRollback = policy.RequireRollbackEvidence == true || modeledOutageOrUncertainty;
        rules.Add(new("verified-rollback", true,
            requiresRollback ? AsState(facts?.VerifiedRollbackReadiness) : OperationalSafetyRuleState.Unconfigured,
            modeledOutageOrUncertainty ? "nonwaivable-for-modeled-disruption-or-unaccounted-impact" : "tenant-rollback-requirement"));
        return rules.AsReadOnly();
    }

    private static OperationalSafetyRuleResult EvaluateOutageLimit(OperationalSafetyPolicy policy, string serviceId,
        OperationalContinuityScenarioResult? scenario, bool complete)
    {
        if (policy.MaximumCriticalOutages is not int limit)
            return new("critical-service-outages", true, OperationalSafetyRuleState.Unknown, "no-outage-objective-configured");
        if (scenario is null)
            return new("critical-service-outages", true, OperationalSafetyRuleState.Unknown, "no-modeled-scenario");

        int lower = scenario.MinimumNewCriticalOutages;
        int upper = scenario.MaximumNewCriticalOutages;
        var focal = scenario.Services.SingleOrDefault(row => row.Id == serviceId);
        if (policy.CriticalService == true && focal is not null && focal.Criticality.ToString() != "Critical")
        {
            string change = focal.Change.ToString();
            if (change == "new-modeled-outage")
                lower++;
            if (change is "new-modeled-outage" or "unknown")
                upper++;
        }

        if (lower > limit)
            return new("critical-service-outages", true, OperationalSafetyRuleState.Violated, "modeled-lower-bound-exceeds-outage-limit");

        bool unclassified = focal is null || scenario.Services.Any(row => (row.Criticality.ToString() is "Unspecified" or "unknown")
            && !(row.Id == serviceId && policy.CriticalService.HasValue));
        return complete && upper <= limit && !unclassified
            ? new("critical-service-outages", true, OperationalSafetyRuleState.Satisfied, "modeled-upper-bound-within-outage-limit")
            : new("critical-service-outages", true, OperationalSafetyRuleState.Unknown, "modeled-outage-upper-bound-or-criticality-not-established");
    }

    private static OperationalSafetyRuleResult EvaluateSchedule(OperationalSafetyPolicy policy, OperationalPolicyWindow? planned)
    {
        var allowed = policy.MaintenanceWindows;
        var frozen = policy.ChangeFreezes ?? [];
        if (allowed is null && frozen.Count == 0)
            return new("change-window", true, OperationalSafetyRuleState.Unconfigured, "no-schedule-constraint-configured");
        if (allowed is not null && !allowed.Any(window => HasRoomOutsideFreeze(window, frozen)))
            return new("change-window", true, OperationalSafetyRuleState.Violated, "no-maintenance-window-outside-change-freezes");
        if (!OperationalSafetyPolicyRules.IsValidWindow(planned))
            return new("change-window", true, OperationalSafetyRuleState.Unknown, "planned-change-window-not-established");

        bool permitted = (allowed is null || allowed.Any(window => window.FromUtc <= planned!.FromUtc && planned.ToUtc <= window.ToUtc))
            && !frozen.Any(window => window.FromUtc < planned!.ToUtc && planned.FromUtc < window.ToUtc);
        return new("change-window", true, AsState(permitted), permitted ? "planned-window-permitted" : "outside-maintenance-or-overlaps-freeze");
    }

    private static bool HasRoomOutsideFreeze(OperationalPolicyWindow allowed, IReadOnlyList<OperationalPolicyWindow> frozen)
    {
        DateTimeOffset cursor = allowed.FromUtc;
        foreach (var freeze in frozen)
        {
            if (freeze.ToUtc <= cursor)
                continue;
            if (freeze.FromUtc > cursor)
                return true;
            cursor = freeze.ToUtc;
            if (cursor >= allowed.ToUtc)
                return false;
        }

        return cursor < allowed.ToUtc;
    }

    private static OperationalSafetyRuleResult CheckNumber(string rule, int? configured, int? actual, int max,
        Func<int, int, bool> satisfies) =>
        configured is not int limit ? new(rule, true, OperationalSafetyRuleState.Unconfigured, "no-limit-configured")
        : actual is not int value || value < 0 || value > max
            ? new(rule, true, OperationalSafetyRuleState.Unknown, "planning-evidence-not-established")
            : new(rule, true, AsState(satisfies(value, limit)), "compared-with-pinned-tenant-limit");

    private static OperationalSafetyRuleResult CheckPreference(string rule, bool? configured, bool? met) =>
        configured == true ? new(rule, false, AsState(met), "adjustable-preference-not-an-execution-gate")
        : new(rule, false, OperationalSafetyRuleState.Unconfigured, "no-preference-configured");

    private static OperationalSafetyRuleState AsState(bool? verified) => verified switch
    {
        true => OperationalSafetyRuleState.Satisfied,
        false => OperationalSafetyRuleState.Violated,
        null => OperationalSafetyRuleState.Unknown,
    };
}
