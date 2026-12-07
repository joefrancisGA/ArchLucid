using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Analysis.HistoricalRevalidation;

/// <summary>
/// Governed, versioned rules for when a corrected finding comparison still requires independent
/// human adjudication before notice or supersession steps may proceed.
/// </summary>
internal interface IHistoricalFindingMaterialityCriteria
{
    string CriteriaVersion { get; }

    bool RequiresHumanAdjudication(
        ProjectScopeKey scope,
        HistoricalFindingChange change,
        Finding? original,
        Finding? corrected);
}