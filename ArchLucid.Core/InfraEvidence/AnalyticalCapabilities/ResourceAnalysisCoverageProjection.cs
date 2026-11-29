using System.Text.Json;

using ArchLucid.Contracts.Analysis;

namespace ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;

/// <summary>Projects the recorded evaluator output without dispatch, interpreting topology, or exposing evidence contents.</summary>
public static class ResourceAnalysisCoverageProjection
{
    public const int Schema = 1;
    public const int MaximumVisibleRows = 250;

    public static ResourceAnalysisCoverageDetail? Create(ResourceAnalysisCoverage.Report report)
    {
        ArgumentNullException.ThrowIfNull(report);

        if (!report.TrustworthyScope || report.Pin is not { Scope.SnapshotId: var artifactId } || artifactId == Guid.Empty)
            return null;

        Dictionary<string, int> counts = report.Cells
            .GroupBy(cell => Token(cell.State.ToString()), StringComparer.Ordinal)
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);
        ResourceAnalysisCoverageRow[] rows = report.Cells
            .OrderByDescending(cell => cell.Reason == ResourceAnalysisCoverage.Reason.UnresolvedEvidenceConflict)
            .ThenBy(cell => cell.State is ResourceAnalysisCoverage.State.EvaluatedWithoutFindings or ResourceAnalysisCoverage.State.NotApplicable)
            .Take(MaximumVisibleRows)
            .Select(cell => new ResourceAnalysisCoverageRow(
                cell.Resource.Id, cell.Resource.Name ?? DisplayName(cell.Resource.Id), cell.Resource.Type, cell.Dimension,
                Token(cell.State.ToString()), Token(cell.Reason.ToString()), cell.FindingCount,
                cell.Deployment?.Release.Engine.Id, cell.Deployment?.Release.Revision))
            .ToArray();
        return new(Schema, report.CoverageState, artifactId, counts, report.Cells.Count - rows.Length, rows);
    }

    private static string DisplayName(string resourceId) => resourceId[(resourceId.LastIndexOf('/') + 1)..];

    private static string Token(string value) => JsonNamingPolicy.SnakeCaseLower.ConvertName(value);
}
