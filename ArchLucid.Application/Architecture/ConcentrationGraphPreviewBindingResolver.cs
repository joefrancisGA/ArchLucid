using ArchLucid.Application.InfraEvidence.OperationalImpact;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.InfraEvidence;

namespace ArchLucid.Application.Architecture;

/// <summary>Maps FND-148 graph-preview options into FND-149/150 evaluator binding.</summary>
internal static class ConcentrationGraphPreviewBindingResolver
{
    internal sealed record Resolution(
        bool WantsConcentration,
        bool IncludeRecordedConcentrationPreview,
        List<SystemicRootCauseConcentrationContingency> ConcentrationContingencies,
        ArchitectureRunSecondOrderAssuranceEvaluator.ConcentrationGraphPreviewBinding? GraphBinding,
        List<string> EvidenceGaps);

    public static Resolution Resolve(SecondOrderRiskAssuranceReceiptRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        return ResolveCore(
            request.IncludeConcentrationPreview,
            request.IncludeRecordedConcentrationPreview,
            request.ConcentrationContingencies,
            request.ConcentrationGraphPreviewOptions);
    }

    public static Resolution Resolve(SystemicRootCausePortfolioCompareRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        bool wantsConcentration = request.IncludeRecordedConcentrationPreview
            || request.ConcentrationContingencies.Count > 0
            || request.ConcentrationGraphPreviewOptions?.ExplicitContingencies.Count > 0
            || request.ConcentrationGraphPreviewOptions?.IncludeAutoN2Contingencies == true;

        return ResolveCore(
            wantsConcentration,
            request.IncludeRecordedConcentrationPreview,
            request.ConcentrationContingencies,
            request.ConcentrationGraphPreviewOptions);
    }

    /// <summary>Forces recorded-graph concentration when a verified shared-module preference is on the compare request path.</summary>
    public static Resolution ResolveSharedModuleRollout(SystemicRootCausePortfolioCompareRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        Resolution baseline = Resolve(request);

        if (baseline.WantsConcentration)
        {
            return baseline;
        }

        return ResolveCore(
            concentrationRequested: true,
            includeRecordedConcentrationPreview: true,
            request.ConcentrationContingencies,
            request.ConcentrationGraphPreviewOptions);
    }

    private static Resolution ResolveCore(
        bool concentrationRequested,
        bool includeRecordedConcentrationPreview,
        IReadOnlyList<SystemicRootCauseConcentrationContingency> concentrationContingencies,
        OperationalDependencyConcentrationGraphPreviewOptions? graphOptions)
    {
        List<SystemicRootCauseConcentrationContingency> merged = concentrationContingencies.ToList();
        ArchitectureRunSecondOrderAssuranceEvaluator.ConcentrationGraphPreviewBinding? graphBinding = null;
        List<string> evidenceGaps = [];

        if (graphOptions is not null)
        {
            if (!OperationalDependencyConcentrationGraphPreviewQuery.TryValidateOptions(
                    graphOptions,
                    out int contingencyBudget,
                    out bool includeAutoN2,
                    out IReadOnlyList<IReadOnlyList<string>> explicitPairs,
                    out string? parseFailure))
            {
                evidenceGaps.Add($"concentration_graph_preview_options_invalid:{parseFailure}");
            }
            else
            {
                graphBinding = new ArchitectureRunSecondOrderAssuranceEvaluator.ConcentrationGraphPreviewBinding(
                    contingencyBudget,
                    includeAutoN2);

                if (includeAutoN2)
                {
                    includeRecordedConcentrationPreview = true;
                }

                foreach (IReadOnlyList<string> row in explicitPairs)
                {
                    merged.Add(new SystemicRootCauseConcentrationContingency
                    {
                        UnavailableDependencyIds = row.ToList(),
                    });
                }
            }
        }

        bool wantsConcentration = concentrationRequested
            && (includeRecordedConcentrationPreview || merged.Count > 0);

        return new Resolution(
            wantsConcentration,
            includeRecordedConcentrationPreview,
            merged,
            graphBinding,
            evidenceGaps);
    }
}