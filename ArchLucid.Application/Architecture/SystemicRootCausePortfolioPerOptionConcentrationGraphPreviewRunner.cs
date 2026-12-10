using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.InfraEvidence;

namespace ArchLucid.Application.Architecture;

/// <summary>FND-149 slice 9: re-run FND-148 concentration preview on each layer option's scoped subgraph.</summary>
internal static class SystemicRootCausePortfolioPerOptionConcentrationGraphPreviewRunner
{
    internal const int MaxOptions = 12;

    internal static List<SystemicRootCausePortfolioOptionConcentrationGraphPreview> Run(
        IReadOnlyList<PortfolioOptionAssessment> options,
        OperationalDependencyGraph? graph,
        PortfolioConcentrationEvaluationContext? concentrationContext,
        SystemicRootCausePortfolioLayerOptionResourceBindingIndex bindingIndex)
    {
        if (graph is null
            || concentrationContext is null
            || !concentrationContext.WantsConcentration
            || !bindingIndex.HasDistinctResourceBindings())
        {
            return [];
        }

        List<SystemicRootCausePortfolioOptionConcentrationGraphPreview> previews = [];
        int optionCount = 0;

        foreach (PortfolioOptionAssessment option in options.OrderBy(static row => row.OptionId, StringComparer.Ordinal))
        {
            if (optionCount >= MaxOptions)
            {
                break;
            }

            if (!bindingIndex.TryGetResourceKeys(option.OptionId, out HashSet<string> resourceKeys))
            {
                continue;
            }

            optionCount++;

            previews.Add(PreviewOption(option.OptionId, graph, concentrationContext, resourceKeys));
        }

        if (previews.Count < 2)
        {
            return [];
        }

        if (!HasDistinctPreviewOutcomes(previews))
        {
            return [];
        }

        return previews;
    }

    private static SystemicRootCausePortfolioOptionConcentrationGraphPreview PreviewOption(
        string optionId,
        OperationalDependencyGraph graph,
        PortfolioConcentrationEvaluationContext concentrationContext,
        HashSet<string> resourceKeys)
    {
        List<string> evidenceGaps = [];
        HashSet<string> optionNodes =
            SecondOrderRiskPortfolioGraphResourceNodeBinding.ResolveNodesForResources(graph, resourceKeys);

        if (resourceKeys.Count > 0 && optionNodes.Count == 0)
        {
            evidenceGaps.Add("portfolio_option_graph_resources_unmapped");

            return new SystemicRootCausePortfolioOptionConcentrationGraphPreview
            {
                OptionId = optionId,
                EvidenceGaps = evidenceGaps,
            };
        }

        HashSet<string> touchNodes = SystemicRootCausePortfolioOptionGraphTouchNodes.Build(graph, optionNodes);

        if (touchNodes.Count > OperationalDependencyGraphInducedSubgraph.MaxNodes)
        {
            evidenceGaps.Add("portfolio_option_concentration_subgraph_budget_exceeded");

            return new SystemicRootCausePortfolioOptionConcentrationGraphPreview
            {
                OptionId = optionId,
                EvidenceGaps = evidenceGaps,
            };
        }

        OperationalDependencyGraph? subgraph = OperationalDependencyGraphInducedSubgraph.TryCreate(graph, touchNodes);

        if (subgraph is null)
        {
            evidenceGaps.Add("portfolio_option_concentration_subgraph_unavailable");

            return new SystemicRootCausePortfolioOptionConcentrationGraphPreview
            {
                OptionId = optionId,
                EvidenceGaps = evidenceGaps,
            };
        }

        List<string> bindingGaps = [];
        List<string> concentrationGaps = ArchitectureRunSecondOrderAssuranceEvaluator.EvaluateConcentrationGaps(
            subgraph,
            concentrationContext.GraphSnapshotId,
            concentrationContext.ProjectScope,
            concentrationContext.IncludeRecordedConcentrationPreview,
            concentrationContext.ConcentrationContingencies,
            concentrationContext.GraphBinding,
            out OperationalDependencyConcentrationGraphPreviewResponse? preview,
            out List<string> _,
            bindingGaps);

        evidenceGaps.AddRange(bindingGaps);

        return new SystemicRootCausePortfolioOptionConcentrationGraphPreview
        {
            OptionId = optionId,
            ConcentrationGraphPreview = preview,
            ConcentrationAdvisoryGaps = concentrationGaps.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList(),
            EvidenceGaps = evidenceGaps.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList(),
        };
    }

    private static bool HasDistinctPreviewOutcomes(
        IReadOnlyList<SystemicRootCausePortfolioOptionConcentrationGraphPreview> previews)
    {
        HashSet<string> signatures = new(StringComparer.Ordinal);

        foreach (SystemicRootCausePortfolioOptionConcentrationGraphPreview preview in previews)
        {
            string signature = string.Join(
                '|',
                preview.ConcentrationAdvisoryGaps.Order(StringComparer.Ordinal));

            signatures.Add($"{signature}:{string.Join(',', preview.EvidenceGaps)}");

            if (signatures.Count >= 2)
            {
                return true;
            }
        }

        return false;
    }
}