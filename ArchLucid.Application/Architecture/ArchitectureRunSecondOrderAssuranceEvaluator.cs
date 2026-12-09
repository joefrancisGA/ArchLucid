using ArchLucid.Application.InfraEvidence.OperationalImpact;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Architecture;

/// <summary>Shared FND-146–148 graph evaluations for portfolio compare and FND-150 receipts.</summary>
public static class ArchitectureRunSecondOrderAssuranceEvaluator
{
    public sealed record Evaluation(
        IReadOnlyList<SecondOrderRiskFailureDomainCandidateReceipt> FailureDomainCandidates,
        OperationalDependencyConcentrationGraphPreviewResponse? ConcentrationGraphPreview,
        IReadOnlyList<string> ConcentrationCompletenessGaps,
        IReadOnlyList<string> SecondOrderAdvisoryGaps,
        IReadOnlyList<string> BindingEvidenceGaps);

    public sealed record ConcentrationGraphPreviewBinding(
        int MaxContingencies = OperationalDependencyConcentrationGraphScenarioBuilder.DefaultMaxContingencies,
        bool IncludeAutoN2Contingencies = false);

    public static Evaluation Evaluate(
        OperationalDependencyGraph graph,
        Guid graphSnapshotId,
        ProjectScopeKey projectScope,
        IReadOnlyList<FailureDomainNodePair> failureDomainPairs,
        bool includeRecordedConcentrationPreview,
        IReadOnlyList<SystemicRootCauseConcentrationContingency> concentrationContingencies,
        ConcentrationGraphPreviewBinding? concentrationGraphPreviewBinding = null)
    {
        List<string> bindingGaps = [];
        List<SecondOrderRiskFailureDomainCandidateReceipt> failureDomainCandidates = [];
        List<string> secondOrderGaps = EvaluateFailureDomainGaps(graph, failureDomainPairs, failureDomainCandidates, bindingGaps);

        OperationalDependencyConcentrationGraphPreviewResponse? concentrationPreview = null;
        List<string> concentrationCompletenessGaps = [];

        if (includeRecordedConcentrationPreview || concentrationContingencies.Count > 0)
        {
            secondOrderGaps.AddRange(
                EvaluateConcentrationGaps(
                    graph,
                    graphSnapshotId,
                    projectScope,
                    includeRecordedConcentrationPreview,
                    concentrationContingencies,
                    concentrationGraphPreviewBinding,
                    out concentrationPreview,
                    out concentrationCompletenessGaps,
                    bindingGaps));
        }

        return new Evaluation(
            failureDomainCandidates,
            concentrationPreview,
            concentrationCompletenessGaps,
            secondOrderGaps.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList(),
            bindingGaps.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList());
    }

    public static List<string> EvaluateFailureDomainGaps(
        OperationalDependencyGraph graph,
        IReadOnlyList<FailureDomainNodePair> failureDomainPairs,
        List<SecondOrderRiskFailureDomainCandidateReceipt> failureDomainCandidates,
        List<string> bindingGaps)
    {
        if (failureDomainPairs.Count == 0)
        {
            return [];
        }

        if (failureDomainPairs.Count > 8)
        {
            return ["failure_domain_pair_budget_exceeded"];
        }

        List<string> gaps = [];

        foreach (FailureDomainNodePair pair in failureDomainPairs)
        {
            if (string.IsNullOrWhiteSpace(pair.PrimaryNodeId) || string.IsNullOrWhiteSpace(pair.StandbyNodeId))
            {
                gaps.Add("failure_domain_pair_invalid");
                bindingGaps.Add("failure_domain_pair_invalid");
                continue;
            }

            string primary = pair.PrimaryNodeId.Trim();
            string standby = pair.StandbyNodeId.Trim();
            FailureDomainIndependenceAdvisoryResponse? advisory =
                FailureDomainIndependenceAdvisoryService.TryEvaluateRecordedGraph(graph, primary, standby);

            if (advisory is null)
            {
                gaps.Add("failure_domain_pair_unavailable");
                bindingGaps.Add("failure_domain_pair_unavailable");
                continue;
            }

            failureDomainCandidates.Add(new SecondOrderRiskFailureDomainCandidateReceipt
            {
                PrimaryNodeId = primary,
                StandbyNodeId = standby,
                Advisory = advisory,
            });

            string? sharedGap = SystemicRootCausePortfolioSecondOrderGapPolicy.TryFormatSharedFailureDomainGap(advisory, primary, standby);

            if (sharedGap is not null)
            {
                gaps.Add(sharedGap);
            }
        }

        return gaps.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
    }

    public static List<string> EvaluateConcentrationGaps(
        OperationalDependencyGraph graph,
        Guid graphSnapshotId,
        ProjectScopeKey projectScope,
        bool includeRecordedConcentrationPreview,
        IReadOnlyList<SystemicRootCauseConcentrationContingency> concentrationContingencies,
        ConcentrationGraphPreviewBinding? concentrationGraphPreviewBinding,
        out OperationalDependencyConcentrationGraphPreviewResponse? concentrationPreview,
        out List<string> concentrationCompletenessGaps,
        List<string> bindingGaps)
    {
        concentrationPreview = null;
        concentrationCompletenessGaps = [];

        if (concentrationContingencies.Count > 8)
        {
            return ["concentration_contingency_budget_exceeded"];
        }

        IReadOnlyList<IReadOnlyList<string>>? additional = concentrationContingencies.Count == 0
            ? null
            : concentrationContingencies
                .Select(row => (IReadOnlyList<string>)row.UnavailableDependencyIds.Order(StringComparer.Ordinal).ToList())
                .ToList();

        int maxContingencies = concentrationGraphPreviewBinding?.MaxContingencies
            ?? OperationalDependencyConcentrationGraphScenarioBuilder.DefaultMaxContingencies;
        bool includeAutoN2 = concentrationGraphPreviewBinding?.IncludeAutoN2Contingencies ?? false;

        OperationalDependencyConcentrationGraphScenarioBuilder.BuildResult? built = includeRecordedConcentrationPreview
            ? OperationalDependencyConcentrationGraphScenarioBuilder.TryBuild(
                graph,
                maxContingencies: maxContingencies,
                additionalContingencies: additional,
                includeAutoN2Contingencies: includeAutoN2)
            : OperationalDependencyConcentrationGraphScenarioBuilder.TryBuild(
                graph,
                maxContingencies: 0,
                additionalContingencies: additional);

        if (built is null)
        {
            bindingGaps.Add("concentration_scenario_unavailable");
            return ["concentration_scenario_unavailable"];
        }

        concentrationCompletenessGaps.AddRange(built.CompletenessGaps);

        if (built.Request is null)
        {
            concentrationPreview = new OperationalDependencyConcentrationGraphPreviewResponse
            {
                CompletenessGaps = built.CompletenessGaps.ToList(),
                AuthorizesExecution = false,
            };

            return built.CompletenessGaps
                .Select(row => $"concentration_completeness:{row}")
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)
                .ToList();
        }

        OperationalDependencyConcentrationPreviewResponse? preview =
            OperationalDependencyConcentrationAdvisoryService.TryPreview(projectScope, graphSnapshotId, built.Request);

        concentrationPreview = new OperationalDependencyConcentrationGraphPreviewResponse
        {
            CompletenessGaps = built.CompletenessGaps.ToList(),
            Preview = preview,
            AuthorizesExecution = false,
        };

        if (preview is null)
        {
            bindingGaps.Add("concentration_preview_invalid");
            return built.CompletenessGaps
                .Select(row => $"concentration_completeness:{row}")
                .Concat(["concentration_preview_invalid"])
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)
                .ToList();
        }

        List<string> gaps = built.CompletenessGaps
            .Select(row => $"concentration_completeness:{row}")
            .ToList();

        foreach (OperationalDependencyConcentrationPreviewCase row in preview.Cases)
        {
            if (row.DefiniteNewCriticalOutages.Count == 0)
            {
                continue;
            }

            string unavailable = string.Join(',', row.UnavailableDependencyIds.Order(StringComparer.Ordinal));
            string outages = string.Join(',', row.DefiniteNewCriticalOutages.Order(StringComparer.Ordinal));
            gaps.Add($"concentration_definite:{unavailable}:{outages}");
        }

        return gaps.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
    }
}