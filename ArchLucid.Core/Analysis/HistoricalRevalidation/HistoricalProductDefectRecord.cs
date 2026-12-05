using ArchLucid.Core.Analysis.HistoricalImpact;

namespace ArchLucid.Core.Analysis.HistoricalRevalidation;

/// <summary>Global product defect. Not scoped to a tenant, workspace, or project.</summary>
public sealed record HistoricalProductDefectRecord(
    Guid DefectId,
    HistoricalProductDefectStatus Status,
    HistoricalLineage.ComponentKind ComponentKind,
    string ComponentId,
    IReadOnlyList<string> AffectedVersions,
    IReadOnlyList<string> AffectedSha256Digests,
    HistoricalCampaign.Severity Severity,
    string CorrectedVersion,
    string CorrectedSha256,
    string CreatedBy,
    DateTimeOffset CreatedUtc,
    string? ConfirmedBy,
    DateTimeOffset? ConfirmedUtc,
    IReadOnlyList<HistoricalProductDefectImageBinding> Images);
