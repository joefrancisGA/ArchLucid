using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Analysis.HistoricalRevalidation;

/// <summary>Conservative default until customer-specific governance criteria are authorized.</summary>
internal sealed class DefaultHistoricalFindingMaterialityCriteria : IHistoricalFindingMaterialityCriteria
{
    internal const string Version = "default-v1";

    public string CriteriaVersion => Version;

    public bool RequiresHumanAdjudication(
        ProjectScopeKey scope,
        HistoricalFindingChange change,
        Finding? original,
        Finding? corrected)
    {
        ArgumentNullException.ThrowIfNull(scope);

        if (change is HistoricalFindingChange.Inconclusive or HistoricalFindingChange.RecommendationEvidenceLost)
            return true;

        if (change == HistoricalFindingChange.DecisionChanged)
        {
            if (original is null || corrected is null)
                return true;

            if (original.Severity >= FindingSeverity.Error || corrected.Severity >= FindingSeverity.Error)
                return true;
        }

        return false;
    }
}