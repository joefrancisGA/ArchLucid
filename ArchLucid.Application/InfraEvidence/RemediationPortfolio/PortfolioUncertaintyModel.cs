using ArchLucid.Application.OperationalDependencies;

using static ArchLucid.Application.InfraEvidence.RemediationPortfolio.PortfolioOptimizationModel;
using static ArchLucid.Application.InfraEvidence.RemediationPortfolio.PortfolioUncertainty;

using UncertaintyFinding = ArchLucid.Application.InfraEvidence.RemediationPortfolio.PortfolioUncertainty.Finding;

namespace ArchLucid.Application.InfraEvidence.RemediationPortfolio;

/// <summary>Every gate is positively triggered. Adding actions can only enable gates or grow an outage union.</summary>
internal sealed class PortfolioUncertaintyModel
{
    private readonly RemediationPortfolioGraph graph;
    private readonly Rollout rollout;
    private readonly Service[] services;
    private readonly World[] worlds;
    private readonly Stage[] stages;
    private readonly Gate[] orderGates;

    private sealed record Gate(UInt128 Trigger, string? Stage, string? Service, string Reason, bool Unknown);
    private sealed record SpanBound(int Service, long Start, long End, UInt128 Trigger, Outage Evidence);
    private sealed record Touch(int Service, UInt128 Trigger);
    private sealed record Preference(UInt128 Trigger, Gate Gate);
    private sealed record World(Scenario Scenario, Gate[] Gates, SpanBound[] Spans, Touch[] Touches, Preference[] Preferences);

    internal UInt128 Scheduled { get; }
    internal UInt128 Mandatory { get; set; }
    internal UInt128 Selectable { get; set; }

    internal PortfolioUncertaintyModel(RemediationPortfolioGraph graph, Capture capture, Rollout rollout)
    {
        this.graph = graph;
        this.rollout = rollout;
        services = capture.Services.ToArray();
        stages = rollout.Stages.ToArray();
        var index = graph.Actions.Select((x, i) => (x.Id, i)).ToDictionary(x => x.Id, x => x.i, StringComparer.Ordinal);
        var serviceIndex = services.Select((x, i) => (x.Id, i)).ToDictionary(x => x.Id, x => x.i, StringComparer.Ordinal);
        var stageIndex = stages.Select((x, i) => (x.Id, i)).ToDictionary(x => x.Id, x => x.i, StringComparer.Ordinal);
        var actionStage = stages.SelectMany((x, i) => x.ActionIds.Select(id => (id, i)))
            .ToDictionary(x => x.id, x => x.i, StringComparer.Ordinal);
        UInt128 Mask(IEnumerable<string> ids) => ids.Aggregate(UInt128.Zero, (mask, id) => mask | Bit(index[id]));
        Scheduled = Mask(actionStage.Keys);
        orderGates = graph.Relationships.Where(edge => edge.Relationship == PortfolioRelationship.Requires
            && actionStage.TryGetValue(edge.FirstActionId, out int action)
            && actionStage.TryGetValue(edge.SecondActionId, out int prerequisite) && prerequisite > action)
            .Select(edge => new Gate(Mask([edge.FirstActionId, edge.SecondActionId]),
                stages[actionStage[edge.FirstActionId]].Id, null, "prerequisite-scheduled-after-dependent", false)).ToArray();

        worlds = rollout.Scenarios.Select(scenario =>
        {
            List<Gate> gates = scenario.Gaps.Select(gap => new Gate(Mask(gap.AllActionIds), null, null, gap.RequiredDiscovery, true)).ToList();
            List<Preference> preferences = [];
            UInt128 reviewed = 0;
            var spans = scenario.Outages.Select(x => new SpanBound(serviceIndex[x.ServiceId], x.Envelope.FromUtc.Ticks,
                x.Envelope.ToUtc.Ticks, Mask(x.AllActionIds), x)).ToArray();

            var reviewMasks = scenario.Services.ToDictionary(row => (row.StageId, row.ServiceId), row => Mask(row.ReviewedActionIds));
            foreach (var row in scenario.Services)
            {
                UInt128 trigger = reviewMasks[(row.StageId, row.ServiceId)];
                UInt128 scheduledHere = trigger & Mask(stages[stageIndex[row.StageId]].ActionIds);
                reviewed |= scheduledHere;
                var service = services[serviceIndex[row.ServiceId]];
                var policy = service.Policy.Effective;
                void Rule(bool? pass, string unknown, string violation, UInt128? when = null)
                {
                    if (pass == true)
                        return;
                    if (when is UInt128 condition)
                    {
                        gates.Add(new(condition, row.StageId, row.ServiceId, pass is null ? unknown : violation, pass is null));
                        return;
                    }

                    for (UInt128 bits = trigger; bits != 0; bits &= bits - 1)
                        gates.Add(new(Bit(Index(bits)), row.StageId, row.ServiceId,
                            pass is null ? unknown : violation, pass is null));
                }
                void Prefer(bool? pass, string label)
                {
                    preferences.Add(new(trigger, new(trigger, row.StageId, row.ServiceId,
                        label + (pass is null ? "-unknown" : pass.Value ? "-met" : "-not-met"), false)));
                }

                if (service.Policy.UnavailableReason is not null)
                {
                    Rule(null, "resolve-effective-safety-policy", "");
                    continue;
                }

                var window = stages[stageIndex[row.StageId]].Window;
                if (policy.MaximumCriticalOutages is null)
                    Rule(null, "establish-critical-outage-objective", "");
                if (service.ReviewedCriticality is null && policy.CriticalService is null)
                    Rule(null, "classify-service-criticality", "");

                var facts = new OperationalSafetyPlanningFacts(window, ModeledAvailabilityBasisPoints: row.MinimumAvailabilityBasisPoints,
                    KnownOperationalRisk: row.MaximumOperationalRisk, AvailableOperators: row.MinimumAvailableOperators,
                    VerifiedRollbackReadiness: row.VerifiedRollbackReadiness);
                foreach (var rule in OperationalSafetyPolicyEvaluator.PlanningRules(policy, facts,
                    row.MaximumOperationalRisk is OperationalRiskBand.High or OperationalRiskBand.Critical))
                {
                    // Downtime depends on the selected interval union, not per-stage planning facts.
                    if (rule.Rule == "downtime" || rule.State == OperationalSafetyRuleState.Unconfigured)
                        continue;
                    bool? pass = rule.State == OperationalSafetyRuleState.Unknown ? null
                        : rule.State == OperationalSafetyRuleState.Satisfied;
                    if (!rule.HardConstraint)
                    {
                        Prefer(pass, rule.Rule);
                        continue;
                    }
                    if (rule.Rule != "change-window")
                    {
                        Rule(pass, "establish-stage-" + rule.Rule, "stage-" + rule.Rule + "-violated");
                        continue;
                    }

                    // A freeze prohibits proposed changes, not passive recovery and monitoring stages.
                    for (UInt128 bits = scheduledHere; bits != 0; bits &= bits - 1)
                        Rule(pass, "establish-stage-change-window", "stage-outside-maintenance-or-overlaps-freeze", Bit(Index(bits)));
                }
                foreach (var span in spans.Where(x => x.Service == serviceIndex[row.ServiceId] && (x.Trigger & trigger) != 0))
                    Rule(row.VerifiedRollbackReadiness, "verify-rollback-for-modeled-disruption", "disruption-rollback-not-ready", span.Trigger);
            }

            foreach (var span in spans)
            {
                foreach (var stage in stages)
                {
                    // A combined failure may begin before one of its triggers is deployed. Requiring a
                    // full trigger review of every overlapping stage prevents reliance on that schedule.
                    if (span.Start < stage.Window.ToUtc.Ticks && stage.Window.FromUtc.Ticks < span.End
                        && !Contains(reviewMasks.GetValueOrDefault((stage.Id, services[span.Service].Id)), span.Trigger))
                        gates.Add(new(span.Trigger, stage.Id, services[span.Service].Id, "review-service-impact-at-intermediate-stage", true));
                }
            }

            for (UInt128 missing = Scheduled & ~reviewed; missing != 0; missing &= missing - 1)
            {
                int i = Index(missing);
                gates.Add(new(Bit(i), stages[actionStage[graph.Actions[i].Id]].Id, null, "review-action-service-dependency-and-disruption", true));
            }

            return new World(scenario, gates.ToArray(), spans, scenario.Services.GroupBy(row => row.ServiceId, StringComparer.Ordinal)
                .Select(group => new Touch(serviceIndex[group.Key], Mask(group.SelectMany(row => row.ReviewedActionIds))))
                .ToArray(), preferences.ToArray());
        }).ToArray();
    }

    internal Verdict Assess(UInt128 mask, long aggregateLimit, List<UncertaintyFinding>? findings = null)
    {
        bool unknown = false;
        bool failed = false;
        void Mark(Gate gate, string? scenario)
        {
            unknown |= gate.Unknown;
            failed |= !gate.Unknown;
            findings?.Add(ToFinding(gate, scenario));
        }

        foreach (var gate in orderGates)
        {
            if (Contains(mask, gate.Trigger))
                Mark(gate, null);
        }

        Span<long> perService = stackalloc long[services.Length];
        foreach (var world in worlds)
        {
            foreach (var gate in world.Gates)
            {
                if (Contains(mask, gate.Trigger))
                    Mark(gate, world.Scenario.Id);
            }
            if (findings is null && failed)
                return Verdict.Infeasible;

            perService.Clear();
            var (total, critical) = Bounds(world, mask, perService);
            if (CeilingServiceMinutes(total) > aggregateLimit)
                Mark(new(mask, null, null, "aggregate-service-minutes-upper-bound-exceeds-limit", false), world.Scenario.Id);

            foreach (var touch in world.Touches)
            {
                if ((mask & touch.Trigger) == 0)
                    continue;
                var service = services[touch.Service];
                var policy = service.Policy.Effective;
                if (policy.MaximumDowntimeSeconds is int downtime && perService[touch.Service] > downtime)
                    Mark(new(mask, null, service.Id, "service-downtime-upper-bound-exceeds-maximum", false), world.Scenario.Id);
                if (policy.MaximumCriticalOutages is int outages && critical > outages)
                    Mark(new(mask, null, service.Id, "critical-outage-upper-bound-exceeds-maximum", false), world.Scenario.Id);
            }
        }

        return failed ? Verdict.Infeasible : unknown ? Verdict.InsufficientEvidence : Verdict.FeasibleWithinModeledBounds;
    }

    internal long WorstServiceSeconds(UInt128 mask)
    {
        Span<long> perService = stackalloc long[services.Length];
        long worst = 0;
        foreach (var world in worlds)
        {
            perService.Clear();
            worst = Math.Max(worst, Bounds(world, mask, perService).Seconds);
        }

        return worst;
    }

    internal IReadOnlyList<UncertaintyFinding> Discovery(UInt128 available) => Freeze(worlds.SelectMany(world => world.Gates
        .Where(gate => gate.Unknown && Contains(available, gate.Trigger)).Select(gate => ToFinding(gate, world.Scenario.Id))));

    internal IReadOnlyList<UncertaintyFinding> FixedExclusions(UInt128 available) =>
        Freeze(orderGates.Where(gate => Contains(available, gate.Trigger)).Select(gate => ToFinding(gate, null))
            .Concat(worlds.SelectMany(world => world.Gates.Where(gate => !gate.Unknown && Contains(available, gate.Trigger))
                .Select(gate => ToFinding(gate, world.Scenario.Id)))));

    internal Alternative Explain(UInt128 mask, PortfolioPareto.Alternative alternative, long limit)
    {
        List<ScenarioBound> bounds = [];
        List<UncertaintyFinding> binding = [];
        List<UncertaintyFinding> preferences = [];
        Span<long> perService = stackalloc long[services.Length];
        foreach (var world in worlds)
        {
            perService.Clear();
            var (seconds, critical) = Bounds(world, mask, perService);
            var usedRows = world.Scenario.Services.Where(row => row.ReviewedActionIds.Any(alternative.Plan.SelectedActionIds.Contains));
            var activeSpans = world.Spans.Where(span => Contains(mask, span.Trigger)).Select(span => span.Evidence).ToArray();
            bounds.Add(new(world.Scenario.Id, world.Scenario.ReviewId, seconds, critical,
                Freeze(stages.Select(stage =>
                {
                    Span<long> scratch = stackalloc long[services.Length];
                    scratch.Clear();
                    var value = Bounds(world, mask, scratch, stage.Window);
                    return new StageBound(stage.Id, value.Seconds, value.Critical);
                })), Freeze(usedRows.Select(row => row.BasisId).Concat(activeSpans.Select(span => span.BasisId))
                    .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)), Freeze(activeSpans)));

            foreach (var touch in world.Touches)
            {
                if ((mask & touch.Trigger) == 0)
                    continue;
                var service = services[touch.Service];
                var policy = service.Policy.Effective;
                if (policy.MaximumDowntimeSeconds == perService[touch.Service])
                    binding.Add(ToFinding(new(mask, null, service.Id, "maximum-service-downtime-binding", false), world.Scenario.Id));
                if (policy.MaximumCriticalOutages == critical)
                    binding.Add(ToFinding(new(mask, null, service.Id, "maximum-critical-outages-binding", false), world.Scenario.Id));
            }

            foreach (var row in usedRows)
            {
                var policy = services.Single(service => service.Id == row.ServiceId).Policy.Effective;
                if (policy.MinimumAvailableOperators is int staff && staff == row.MinimumAvailableOperators)
                    binding.Add(ToFinding(new(mask, row.StageId, row.ServiceId, "minimum-available-operators-binding", false), world.Scenario.Id));
                if (policy.MinimumAvailabilityBasisPoints is int uptime && uptime == row.MinimumAvailabilityBasisPoints)
                    binding.Add(ToFinding(new(mask, row.StageId, row.ServiceId, "minimum-availability-binding", false), world.Scenario.Id));
                if (policy.MaximumOperationalRisk is { } risk && risk == row.MaximumOperationalRisk)
                    binding.Add(ToFinding(new(mask, row.StageId, row.ServiceId, "maximum-operational-risk-binding", false), world.Scenario.Id));
            }

            preferences.AddRange(world.Preferences.Where(row => (mask & row.Trigger) != 0)
                .Select(row => ToFinding(row.Gate, world.Scenario.Id)));
        }

        return new(rollout.Id, rollout.Kind, alternative, Freeze(bounds), Freeze(binding), Freeze(preferences),
            bounds.Max(x => x.ServiceSecondsUpperBound), limit - alternative.Plan.Usage.Disruption);
    }

    private (long Seconds, int Critical) Bounds(World world, UInt128 mask, Span<long> perService, OperationalPolicyWindow? window = null)
    {
        // The frozen spans are sorted by service then time. Merge half-open intervals for each service before
        // summation; overlapping failures of the same service are not independent or additive.
        int current = -1;
        long first = 0;
        long last = 0;
        foreach (var row in world.Spans)
        {
            if (!Contains(mask, row.Trigger))
                continue;
            long start = Math.Max(row.Start, window?.FromUtc.Ticks ?? row.Start);
            long end = Math.Min(row.End, window?.ToUtc.Ticks ?? row.End);
            if (start >= end)
                continue;
            if (current != row.Service || start > last)
            {
                if (current >= 0)
                    perService[current] += (last - first) / TimeSpan.TicksPerSecond;
                current = row.Service;
                first = start;
                last = end;
            }
            else
                last = Math.Max(last, end);
        }
        if (current >= 0)
            perService[current] += (last - first) / TimeSpan.TicksPerSecond;

        long seconds = 0;
        int critical = 0;
        for (int i = 0; i < perService.Length; i++)
        {
            seconds += perService[i];
            if (perService[i] > 0 && (services[i].ReviewedCriticality == true || services[i].Policy.Effective.CriticalService == true))
                critical++;
        }

        return (seconds, critical);
    }

    internal UncertaintyFinding DescribeGate(UInt128 mask, string reason, bool unknown = false) =>
        ToFinding(new(mask, null, null, reason, unknown), null);

    private UncertaintyFinding ToFinding(Gate gate, string? scenario) => new(rollout.Id, scenario, gate.Stage, gate.Service,
        Freeze(Enumerable.Range(0, graph.Actions.Count).Where(i => Contains(gate.Trigger, Bit(i))).Select(i => graph.Actions[i].Id)), gate.Reason, gate.Unknown);
    internal static long CeilingServiceMinutes(long seconds) => (seconds + 59) / 60;
    private static IReadOnlyList<T> Freeze<T>(IEnumerable<T> rows) => RemediationPortfolioGraph.Freeze(rows);
}
