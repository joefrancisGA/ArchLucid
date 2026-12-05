using ArchLucid.Application.Analysis;
using ArchLucid.Application.OperationalDependencies;

using static ArchLucid.Application.InfraEvidence.RemediationPortfolio.PortfolioUncertainty;

namespace ArchLucid.Application.InfraEvidence.RemediationPortfolio;

internal static class PortfolioUncertaintyInput
{
    internal const int MaxServices = 32;
    private const int MaxRollouts = 6;
    private const int MaxStages = 8;
    private const int MaxScenarios = 8;
    private const int MaxRows = 128;
    private const int MaxEvidenceTerms = 16_384;

    internal static (Request? Request, string? Digest) Snapshot(RemediationPortfolioGraph graph, Request request)
    {
        if (request.Planning is not { } candidate || request.Capture is not { } capture
            || request.MaxAlternatives is < 1 or > BoundedRemediationPortfolioOptimizer.MaxReturnedAlternatives
            || PortfolioOptimizationInput.Snapshot(graph, candidate) is not { } planning
            || request.TighterDisruptionLimit is long tighter && (tighter < 0 || tighter >= planning.Limits.Disruption)
            || !Rows(capture.Services, MaxServices) || capture.Services.Count == 0
            || !Rows(capture.Rollouts, MaxRollouts) || capture.Rollouts.Count == 0
            || !Unique(capture.Services.Select(x => x.Id)) || !Unique(capture.Rollouts.Select(x => x.Id)))
            return default;

        var project = graph.Binding.Scope.Project;
        OperationalDependencyScope scope = new(project.TenantId, project.WorkspaceId, project.ProjectId);
        List<Service> services = [];
        foreach (var service in capture.Services)
        {
            if (service.Policy is not { Effective: { } effective } policy || !OperationalSafetyPolicyRules.IsValidServiceId(service.Id)
                || !Rows(policy.Sources, 4) || policy.Sources.Any(x => x.Length > 1_024)
                || policy.UnavailableReason?.Length > 256 || !Rows(effective.ChangeFreezes ?? [], 8)
                || !Rows(effective.MaintenanceWindows ?? [], 8))
                return default;

            var frozen = policy with
            {
                Sources = Freeze(policy.Sources),
                Effective = effective with
                {
                    ChangeFreezes = effective.ChangeFreezes is null ? null : Freeze(effective.ChangeFreezes),
                    MaintenanceWindows = effective.MaintenanceWindows is null ? null : Freeze(effective.MaintenanceWindows),
                },
            };
            if (!OperationalSafetyPolicyRules.Matches(frozen, scope, service.Id))
                return default;
            services.Add(service with { Policy = frozen });
        }

        if (services.Select(x => x.Policy.ProjectRevision).Distinct().Count() != 1)
            return default;

        var serviceIds = services.Select(x => x.Id).ToHashSet(StringComparer.Ordinal);
        var actionIds = graph.Actions.Select(x => x.Id).ToHashSet(StringComparer.Ordinal);
        List<Rollout> rollouts = [];
        int evidenceTerms = 0;
        foreach (var rollout in capture.Rollouts)
        {
            if (!Token(rollout.Id) || !Enum.IsDefined(rollout.Kind) || !Rows(rollout.Stages, MaxStages)
                || rollout.Stages.Count == 0 || !Rows(rollout.Scenarios, MaxScenarios) || rollout.Scenarios.Count == 0
                || !Unique(rollout.Stages.Select(x => x.Id)) || !Unique(rollout.Scenarios.Select(x => x.Id)))
                return default;

            List<Stage> stages = [];
            HashSet<string> scheduled = new(StringComparer.Ordinal);
            foreach (var stage in rollout.Stages)
            {
                if (!Token(stage.Id) || !OperationalSafetyPolicyRules.IsValidWindow(stage.Window)
                    || !Ids(stage.ActionIds, actionIds, allowEmpty: true) || !stage.ActionIds.All(scheduled.Add))
                    return default;
                stages.Add(stage with { ActionIds = CanonicalIds(stage.ActionIds) });
            }

            stages.Sort((a, b) => a.Window.FromUtc.CompareTo(b.Window.FromUtc));
            if (stages.Zip(stages.Skip(1)).Any(pair => pair.First.Window.ToUtc != pair.Second.Window.FromUtc)
                || !OperationalSafetyPolicyRules.IsValidWindow(new(stages[0].Window.FromUtc, stages[^1].Window.ToUtc))
                || !Ids(rollout.RequiredActionIds, scheduled, allowEmpty: true)
                || rollout.Kind == RolloutKind.Staged && stages.Count(x => x.ActionIds.Count != 0) < 2
                || rollout.Kind == RolloutKind.Compensating && rollout.RequiredActionIds.Count == 0)
                return default;
            Dictionary<string, HashSet<string>> stageActions = new(StringComparer.Ordinal);
            HashSet<string> earlier = new(StringComparer.Ordinal);
            foreach (var stage in stages)
            {
                earlier.UnionWith(stage.ActionIds);
                stageActions.Add(stage.Id, new(earlier, StringComparer.Ordinal));
            }

            List<Scenario> scenarios = [];
            foreach (var scenario in rollout.Scenarios)
            {
                if (!Token(scenario.Id) || !Token(scenario.ReviewId) || !Rows(scenario.Services, MaxRows)
                    || !Rows(scenario.Outages, MaxRows) || !Rows(scenario.Gaps, MaxRows)
                    || !Unique(scenario.Services.Select(x => (x.StageId, x.ServiceId))))
                    return default;

                List<ServiceEvidence> evidence = [];
                foreach (var row in scenario.Services)
                {
                    if (!Token(row.StageId) || !stageActions.TryGetValue(row.StageId, out var assigned)
                        || !serviceIds.Contains(row.ServiceId) || !Ids(row.ReviewedActionIds, assigned)
                        || !Token(row.BasisId) || row.MinimumAvailabilityBasisPoints is < 0 or > 10_000
                        || row.MinimumAvailableOperators < 0
                        || row.MaximumOperationalRisk is { } risk && !Enum.IsDefined(risk))
                        return default;
                    evidence.Add(row with { ReviewedActionIds = CanonicalIds(row.ReviewedActionIds) });
                }

                evidenceTerms += evidence.Sum(row => row.ReviewedActionIds.Count) + scenario.Outages.Count * (evidence.Count + stages.Count)
                    + scenario.Gaps.Count;
                if (evidenceTerms > MaxEvidenceTerms)
                    return default;

                var covered = evidence.SelectMany(x => x.ReviewedActionIds.Select(id => (x.ServiceId, id))).ToHashSet();
                List<Outage> outages = [];
                foreach (var row in scenario.Outages)
                {
                    if (!serviceIds.Contains(row.ServiceId) || !Ids(row.AllActionIds, scheduled)
                        || !row.AllActionIds.All(action => covered.Contains((row.ServiceId, action)))
                        || !OperationalSafetyPolicyRules.IsValidWindow(row.Envelope) || row.Envelope.FromUtc < stages[0].Window.FromUtc
                        || row.Envelope.ToUtc > stages[^1].Window.ToUtc || !Token(row.BasisId)
                        || row.Kind is not (PortfolioEstimateKind.Measured or PortfolioEstimateKind.ReviewedEstimate))
                        return default;
                    outages.Add(row with { AllActionIds = CanonicalIds(row.AllActionIds) });
                }

                if (scenario.Gaps.Any(row => !Ids(row.AllActionIds, scheduled) || !Token(row.RequiredDiscovery)))
                    return default;

                scenarios.Add(scenario with
                {
                    Services = Freeze(evidence.OrderBy(x => x.StageId, StringComparer.Ordinal).ThenBy(x => x.ServiceId, StringComparer.Ordinal)),
                    Outages = Freeze(outages.OrderBy(x => x.ServiceId, StringComparer.Ordinal).ThenBy(x => x.Envelope.FromUtc)
                        .ThenBy(x => x.Envelope.ToUtc).ThenBy(x => x.BasisId, StringComparer.Ordinal).ThenBy(x => x.Kind)
                        .ThenBy(x => IdKey(x.AllActionIds), StringComparer.Ordinal)),
                    Gaps = Freeze(scenario.Gaps.Select(x => x with { AllActionIds = CanonicalIds(x.AllActionIds) })
                        .OrderBy(x => x.RequiredDiscovery, StringComparer.Ordinal).ThenBy(x => IdKey(x.AllActionIds), StringComparer.Ordinal)),
                });
            }

            rollouts.Add(rollout with
            {
                Stages = Freeze(stages),
                RequiredActionIds = CanonicalIds(rollout.RequiredActionIds),
                Scenarios = Freeze(scenarios.OrderBy(x => x.Id, StringComparer.Ordinal)),
            });
        }

        var common = rollouts[0];
        if (rollouts.Any(rollout => rollout.Stages[0].Window.FromUtc != common.Stages[0].Window.FromUtc
            || rollout.Stages[^1].Window.ToUtc != common.Stages[^1].Window.ToUtc
            || !rollout.Scenarios.Select(x => x.Id).SequenceEqual(common.Scenarios.Select(x => x.Id))))
            return default;

        var snapshot = request with
        {
            Planning = planning,
            Capture = new(Freeze(services.OrderBy(x => x.Id, StringComparer.Ordinal)),
                Freeze(rollouts.OrderBy(x => x.Id, StringComparer.Ordinal))),
        };
        return (snapshot, AnalysisDependencyFingerprint.Digest(new { PortfolioUncertainty.Version, Request = snapshot }));
    }

    private static bool Ids(IReadOnlyList<string>? ids, HashSet<string> allowed, bool allowEmpty = false) =>
        Rows(ids, RemediationPortfolioGraphBuilder.MaxActions) && (allowEmpty || ids!.Count != 0)
        && ids!.All(allowed.Contains) && Unique(ids!);

    private static bool Token(string? value) => value is { Length: > 0 and <= 256 } && value == value.Trim() && !value.Any(char.IsControl);
    private static bool Rows<T>(IReadOnlyList<T>? rows, int maximum) =>
        rows is not null && rows.Count <= maximum && rows.All(row => row is not null);
    private static bool Unique<T>(IEnumerable<T> keys) => keys.Distinct().Count() == keys.Count();
    private static string IdKey(IEnumerable<string> ids) => string.Join("\u001f", ids);
    private static IReadOnlyList<string> CanonicalIds(IEnumerable<string> ids) => Freeze(ids.Order(StringComparer.Ordinal));
    private static IReadOnlyList<T> Freeze<T>(IEnumerable<T> rows) => RemediationPortfolioGraph.Freeze(rows);
}
