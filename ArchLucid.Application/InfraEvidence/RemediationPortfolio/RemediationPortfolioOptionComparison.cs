namespace ArchLucid.Application.InfraEvidence.RemediationPortfolio;

internal enum RemediationCausalLayer { Resource, SharedModule, Guardrail }
internal enum RemediationPrerequisite { Region, Sku, Quota, Policy }
internal enum RemediationPrerequisiteState { Unknown, Met, NotMet }
internal enum PortfolioOptionStatus { InvalidSelection, Infeasible, PrerequisiteFailed, PrerequisiteUnknown, ReadyWithinModeledBounds }

internal sealed record PortfolioOption(string Id, RemediationCausalLayer Layer, IReadOnlyList<string> ActionIds);
internal sealed record RemediationPrerequisiteCheck(string ActionId, RemediationPrerequisite Requirement,
    RemediationPrerequisiteState State, string EvidenceId);
internal sealed record PortfolioPrerequisiteReceipt(PortfolioOptimizationPin Pin, DateTimeOffset ObservedAt,
    DateTimeOffset ExpiresAt, IReadOnlyList<RemediationPrerequisiteCheck> Checks);
internal sealed record PortfolioPrerequisiteAssessment(string ActionId, RemediationPrerequisite Requirement,
    RemediationPrerequisiteState State, string? EvidenceId);
internal sealed record PortfolioOptionAssessment(string OptionId, RemediationCausalLayer Layer, PortfolioOptionStatus Status,
    PortfolioAdvisoryPlan? Plan, IReadOnlyList<PortfolioIssue> Issues)
{
    /// <summary>Scoped evidence for evaluated actions only. This is not execution approval.</summary>
    internal IReadOnlyList<PortfolioPrerequisiteAssessment> Prerequisites { get; init; } = [];
}
internal sealed record PortfolioOptionsComparison(IReadOnlyList<PortfolioOptionAssessment> Options,
    PortfolioOptionAssessment? BestReadyOption);

/// <summary>FND-143: prefer verified shared-module layer only on objective ties within modeled bounds.</summary>
internal sealed record VerifiedSharedModulePreference(string ModuleOptionId);

/// <summary>
/// Compares explicit action sets against the same authorized planning input. Estimates,
/// dependency closure, scenario weights and non-duplicated benefit come from the existing
/// portfolio model. A ready option is a bounded advisory result, never execution approval.
/// </summary>
internal static class RemediationPortfolioOptionComparison
{
    internal static PortfolioOptionsComparison? Compare(PortfolioOptimizationPin pin, RemediationPortfolioGraph graph,
        PortfolioOptimizationRequest request, IReadOnlyList<PortfolioOption> options, PortfolioPrerequisiteReceipt? receipt,
        DateTimeOffset now, VerifiedSharedModulePreference? verifiedSharedModulePreference = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (pin != new PortfolioOptimizationPin(graph.Binding, graph.GraphSha256)
            || request.Pin != pin || request.TopN?.Pin != pin || !graph.CanEvaluateSelections
            || options.Count is < 1 or > 12
            || options.Any(row => row is null || string.IsNullOrWhiteSpace(row.Id) || !Enum.IsDefined(row.Layer))
            || options.Select(row => row.Id).Distinct(StringComparer.Ordinal).Count() != options.Count
            || PortfolioOptimizationInput.Snapshot(graph, request) is not { } input)
        {
            return null;
        }

        var proof = receipt is not null && receipt.Pin == pin && receipt.ObservedAt <= now && receipt.ExpiresAt > now
            && receipt.Checks.Count <= graph.Actions.Count * 8
            ? receipt.Checks.ToLookup(row => (row.ActionId, row.Requirement))
            : null;
        var model = new PortfolioOptimizationModel(graph, input);
        var actionIndices = graph.Actions.Select((node, index) => (node.Id, index))
            .ToDictionary(row => row.Id, row => row.index, StringComparer.Ordinal);
        var requirements = Enum.GetValues<RemediationPrerequisite>();
        List<PortfolioOptionAssessment> assessments = [];

        foreach (var option in options.OrderBy(row => row.Id, StringComparer.Ordinal))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var ids = option.ActionIds;
            PortfolioOptionAssessment Result(PortfolioOptionStatus status, IReadOnlyList<PortfolioIssue> issues,
                PortfolioAdvisoryPlan? plan = null) => new(option.Id, option.Layer, status, plan, issues);

            if (ids.Count is < 1 || ids.Count > actionIndices.Count
                || ids.Distinct(StringComparer.Ordinal).Count() != ids.Count || ids.Any(id => !actionIndices.ContainsKey(id)))
            {
                assessments.Add(Result(PortfolioOptionStatus.InvalidSelection, [new(option.Id, "invalid_option_actions")]));
                continue;
            }

            UInt128 selected = ids.Aggregate(UInt128.Zero,
                (mask, id) => mask | PortfolioOptimizationModel.Bit(actionIndices[id]));

            if (!PortfolioOptimizationModel.Contains(selected, model.Mandatory)
                || ids.Any(id => !PortfolioOptimizationModel.Contains(selected,
                    model.Closure(PortfolioOptimizationModel.Bit(actionIndices[id])))))
            {
                assessments.Add(Result(PortfolioOptionStatus.InvalidSelection, [new(option.Id, "required_action_missing")]));
                continue;
            }

            if (!PortfolioOptimizationModel.Contains(model.Available, selected))
            {
                assessments.Add(Result(PortfolioOptionStatus.PrerequisiteUnknown, [new(option.Id, "model_evidence_unavailable")]));
                continue;
            }

            if (!model.IsFeasible(selected))
            {
                assessments.Add(Result(PortfolioOptionStatus.Infeasible, [new(option.Id, "modeled_constraints_exceeded")]));
                continue;
            }

            List<PortfolioIssue> issues = [];
            List<PortfolioPrerequisiteAssessment> prerequisites = [];
            bool hasVerifiedFailure = false;
            foreach (var id in ids.Order(StringComparer.Ordinal))
            foreach (var requirement in requirements)
            {
                var rows = proof?[(id, requirement)].Take(2).ToArray();
                if (rows is not [var check] || string.IsNullOrWhiteSpace(check.EvidenceId)
                    || check.State is not (RemediationPrerequisiteState.Met or RemediationPrerequisiteState.NotMet))
                {
                    prerequisites.Add(new(id, requirement, RemediationPrerequisiteState.Unknown, null));
                    issues.Add(new(id, $"{requirement}:unverified"));
                }
                else
                {
                    prerequisites.Add(new(id, requirement, check.State, check.EvidenceId));
                    if (check.State == RemediationPrerequisiteState.NotMet)
                    {
                        hasVerifiedFailure = true;
                        issues.Add(new(id, $"{requirement}:not-met"));
                    }
                }
            }

            var optionAssessment = issues.Count == 0
                ? Result(PortfolioOptionStatus.ReadyWithinModeledBounds, [], model.Describe(selected))
                : Result(hasVerifiedFailure ? PortfolioOptionStatus.PrerequisiteFailed : PortfolioOptionStatus.PrerequisiteUnknown,
                    RemediationPortfolioGraph.Freeze(issues));
            assessments.Add(optionAssessment with { Prerequisites = RemediationPortfolioGraph.Freeze(prerequisites) });
        }

        var best = assessments.Where(row => row.Plan is not null)
            .OrderByDescending(row => row.Plan!.ModeledCoveragePoints)
            .ThenBy(row => row.Plan!.Usage.Disruption)
            .ThenBy(row => row.Plan!.Usage.Cost)
            .ThenBy(row => PreferenceRank(row, verifiedSharedModulePreference))
            .ThenBy(row => row.OptionId, StringComparer.Ordinal).FirstOrDefault();
        return new(RemediationPortfolioGraph.Freeze(assessments), best);
    }

    private static int PreferenceRank(
        PortfolioOptionAssessment row,
        VerifiedSharedModulePreference? preference)
    {
        if (preference is null
            || !string.Equals(row.OptionId, preference.ModuleOptionId, StringComparison.Ordinal)
            || row.Layer != RemediationCausalLayer.SharedModule)
        {
            return 1;
        }

        return 0;
    }
}
