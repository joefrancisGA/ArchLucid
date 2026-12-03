using static ArchLucid.Application.InfraEvidence.RemediationPortfolio.PortfolioOptimizationModel;
using static ArchLucid.Application.InfraEvidence.RemediationPortfolio.PortfolioUncertainty;

using UncertaintyFinding = ArchLucid.Application.InfraEvidence.RemediationPortfolio.PortfolioUncertainty.Finding;

namespace ArchLucid.Application.InfraEvidence.RemediationPortfolio;

public sealed partial class BoundedRemediationPortfolioOptimizer
{
    public PortfolioUncertainty.Result OptimizeUnderUncertainty(PortfolioUncertainty.Pin authorizedPin, RemediationPortfolioGraph graph,
        PortfolioUncertainty.Request request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(authorizedPin);
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(request);
        long started = clock.GetTimestamp();

        var graphPin = new PortfolioOptimizationPin(graph.Binding, graph.GraphSha256);
        if (authorizedPin.Graph != graphPin || request.Planning?.Pin != graphPin || request.Planning.TopN?.Pin != graphPin)
            return Rejected(Verdict.InvalidInput, "scope-or-current-graph-pin-mismatch");
        if (cancellationToken.IsCancellationRequested)
            return Rejected(Verdict.SearchInterrupted, "cancelled-before-validation");
        if (!graph.CanEvaluateSelections)
            return Rejected(Verdict.InsufficientEvidence, "complete-the-pinned-dependency-graph");

        var (snapshot, digest) = PortfolioUncertaintyInput.Snapshot(graph, request);
        if (snapshot is null || !string.Equals(digest, authorizedPin.CaptureSha256, StringComparison.Ordinal))
            return Rejected(Verdict.InvalidInput, "invalid-capture-or-authorized-input-pin-mismatch");

        int remainingNodes = snapshot.Planning.Search.MaxSearchNodes;
        int remainingRuns = snapshot.Capture.Rollouts.Count * (snapshot.TighterDisruptionLimit.HasValue ? 2 : 1);
        var actionIndex = graph.Actions.Select((action, i) => (action.Id, i)).ToDictionary(x => x.Id, x => x.i, StringComparer.Ordinal);
        var modes = snapshot.Capture.Rollouts.Select(rollout => (rollout, model: new PortfolioUncertaintyModel(graph, snapshot.Capture, rollout)))
            .ToArray();

        var original = Run(snapshot.Planning.Limits.Disruption, explain: true);
        Sensitivity? sensitivity = null;
        if (snapshot.TighterDisruptionLimit is long hypothetical)
        {
            var projected = Run(hypothetical, explain: false);
            bool? changed = original.Complete && projected.Complete
                ? original.Recommended?.RolloutId != projected.Recommended?.RolloutId ||
                    !(original.Recommended?.Portfolio.Plan.SelectedActionIds ?? [])
                     .SequenceEqual(projected.Recommended?.Portfolio.Plan.SelectedActionIds ?? [])
                : null;
            sensitivity = new(hypothetical, projected.Verdict, changed, projected.Recommended?.RolloutId,
                projected.Recommended?.Portfolio.Plan.SelectedActionIds ?? [], projected.Work);
        }

        return new(PortfolioUncertainty.Version, original.Verdict, digest, original.Complete, original.Modes, original.Recommended,
            sensitivity, RemediationPortfolioGraph.Freeze(snapshot.Capture.Services.Select(row => row.Policy.Pin)),
            RemediationPortfolioGraph.SortIssues(original.Issues));

        UInt128 Mask(IEnumerable<string> ids) => ids.Aggregate(UInt128.Zero, (mask, id) => mask | Bit(actionIndex[id]));

        Pass Run(long limit, bool explain)
        {
            List<RolloutResult> results = [];
            List<PortfolioIssue> issues = [];
            int work = 0;
            foreach (var (rollout, model) in modes)
            {
                long ticks = (snapshot.Planning.Search.Timeout - clock.GetElapsedTime(started)).Ticks;
                var stopped = cancellationToken.IsCancellationRequested ? PortfolioPareto.Status.Cancelled
                    : ticks <= 0 ? PortfolioPareto.Status.TimeLimit
                    : remainingNodes == 0 ? PortfolioPareto.Status.WorkLimit : (PortfolioPareto.Status?)null;
                int divisor = remainingRuns--;

                if (stopped is { } stop)
                {
                    results.Add(new(rollout.Id, rollout.Kind, Verdict.SearchInterrupted, stop, false, 0, [], [], []));
                    continue;
                }

                var planning = snapshot.Planning with
                {
                    MandatoryActionIds = RemediationPortfolioGraph.Freeze(snapshot.Planning.MandatoryActionIds
                        .Concat(rollout.RequiredActionIds).Distinct(StringComparer.Ordinal)),
                    Limits = snapshot.Planning.Limits with { Disruption = limit },
                    Search = snapshot.Planning.Search with
                    {
                        MaxSearchNodes = Math.Max(1, remainingNodes / divisor),
                        Timeout = TimeSpan.FromTicks(Math.Max(1, ticks / divisor)),
                    },
                };
                var result = OptimizeAlternativesCore(graphPin, graph, new(planning, explain ? snapshot.MaxAlternatives : 1),
                    cancellationToken, model);
                remainingNodes -= result.EvaluatedSearchNodes;
                work += result.EvaluatedSearchNodes;
                issues.AddRange(result.Issues);

                var discovery = model.Discovery(model.Selectable | model.Mandatory).ToList();
                var exclusions = model.FixedExclusions(model.Selectable | model.Mandatory).ToList();
                var raw = result.Alternatives;
                UInt128 recommended = raw.Count == 0 ? 0 : Mask(raw[0].Plan.SelectedActionIds);
                if (explain && !cancellationToken.IsCancellationRequested)
                {
                    // Bound diagnostics independently of the search frontier. Exclusions are conditional on the
                    // best returned selection, not a claim that the action is impossible in every portfolio.
                    var probes = new List<UncertaintyFinding>();
                    if (model.Mandatory != 0)
                        _ = model.Assess(model.Mandatory, limit, probes);
                    if (raw.Count > 0)
                    {
                        var evaluated = new PortfolioOptimizationModel(graph, planning, model);
                        UInt128 next = evaluated.Searchable & ~recommended & model.Selectable;
                        for (int probed = 0; next != 0 && probed < 16 && !cancellationToken.IsCancellationRequested
                            && clock.GetElapsedTime(started) < snapshot.Planning.Search.Timeout; probed++, next &= next - 1)
                        {
                            UInt128 closure = recommended | evaluated.Closure(Bit(Index(next)));
                            var severity = model.Assess(closure, limit, probes);
                            if (severity == Verdict.FeasibleWithinModeledBounds && !evaluated.IsFeasible(closure))
                                probes.Add(model.DescribeGate(closure, "combination-conflicts-or-exceeds-cost-or-staffing"));
                        }
                    }

                    discovery.AddRange(probes.Where(x => x.EvidenceGap));
                    exclusions.AddRange(probes.Where(x => !x.EvidenceGap));
                }

                foreach (var issue in result.Issues.Where(x => actionIndex.TryGetValue(x.SubjectId, out int i)
                    && Contains(model.Scheduled, Bit(i))))
                {
                    UInt128 action = Mask([issue.SubjectId]);
                    if (issue.Reason is "resource_estimate_missing" or "prerequisite_resource_estimate_missing")
                        discovery.Add(model.DescribeGate(action, issue.Reason, unknown: true));
                    else
                        exclusions.Add(model.DescribeGate(action, issue.Reason));
                }
                if (result.Outcome == PortfolioPareto.Status.GraphUnavailable && model.Mandatory != 0)
                    discovery.Add(model.DescribeGate(model.Mandatory, "complete-mandatory-closure-evidence", unknown: true));
                if (result.Outcome == PortfolioPareto.Status.Infeasible && model.Mandatory != 0)
                    exclusions.Add(model.DescribeGate(model.Mandatory, "mandatory-closure-infeasible-under-pinned-model"));

                var verdict = result.Outcome switch
                {
                    PortfolioPareto.Status.InvalidInput => Verdict.InvalidInput,
                    PortfolioPareto.Status.GraphUnavailable => Verdict.InsufficientEvidence,
                    PortfolioPareto.Status.Infeasible => Verdict.Infeasible,
                    PortfolioPareto.Status.Complete => recommended != 0 ? Verdict.FeasibleWithinModeledBounds
                        : discovery.Count > 0 ? Verdict.InsufficientEvidence : Verdict.Infeasible,
                    _ => Verdict.SearchInterrupted,
                };
                var alternatives = raw.Where(row => row.Plan.SelectedActionIds.Count > 0).Select(row =>
                {
                    UInt128 selected = Mask(row.Plan.SelectedActionIds);
                    return explain ? model.Explain(selected, row, limit) : new Alternative(
                        rollout.Id, rollout.Kind, row, [], [], [], model.WorstServiceSeconds(selected), limit - row.Plan.Usage.Disruption);
                });
                results.Add(new(rollout.Id, rollout.Kind, verdict, result.Outcome, result.OutputTruncated, result.EvaluatedSearchNodes,
                    RemediationPortfolioGraph.Freeze(alternatives), RemediationPortfolioGraph.Freeze(Deduplicate(discovery)),
                    RemediationPortfolioGraph.Freeze(Deduplicate(exclusions))));
            }

            // Every mode compares coverage, currency and disruption against the same no-change baseline.
            // The no-change frontier point is never returned as an actionable recommendation.
            var best = results.SelectMany(row => row.Alternatives).OrderByDescending(row => row.Portfolio.Plan.ModeledCoveragePoints)
                .ThenBy(row => row.Portfolio.Plan.Usage.Cost).ThenBy(row => row.WorstCaseServiceSeconds)
                .ThenBy(row => row.RolloutId, StringComparer.Ordinal).FirstOrDefault();
            bool complete = results.All(row => row.SearchStatus is PortfolioPareto.Status.Complete or PortfolioPareto.Status.Infeasible
                or PortfolioPareto.Status.GraphUnavailable);
            var verdictOverall = results.Any(row => row.Verdict == Verdict.InvalidInput) ? Verdict.InvalidInput
                : best is not null ? Verdict.FeasibleWithinModeledBounds
                : !complete ? Verdict.SearchInterrupted
                : results.Any(row => row.Verdict == Verdict.InsufficientEvidence) ? Verdict.InsufficientEvidence : Verdict.Infeasible;
            return new(verdictOverall, complete, RemediationPortfolioGraph.Freeze(results), best, work, issues);
        }
    }

    private static IEnumerable<UncertaintyFinding> Deduplicate(IEnumerable<UncertaintyFinding> rows) =>
        rows.DistinctBy(x => (x.ScenarioId, x.StageId, x.ServiceId, x.Reason, x.EvidenceGap, string.Join("\u001f", x.ActionIds)));

    private static PortfolioUncertainty.Result Rejected(Verdict verdict, string reason) =>
        new(PortfolioUncertainty.Version, verdict, null, false, [], null, null, [], [new("uncertainty", reason)]);

    private sealed record Pass(Verdict Verdict, bool Complete, IReadOnlyList<RolloutResult> Modes, Alternative? Recommended,
        int Work, IReadOnlyList<PortfolioIssue> Issues);
}
