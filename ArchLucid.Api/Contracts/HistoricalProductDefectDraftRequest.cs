using ArchLucid.Core.Analysis.HistoricalImpact;
using ArchLucid.Core.Analysis.HistoricalRevalidation;

namespace ArchLucid.Api.Contracts;

public sealed class HistoricalProductDefectDraftRequest
{
    public Guid DefectId { get; init; }

    public HistoricalLineage.ComponentKind ComponentKind { get; init; }

    public string ComponentId { get; init; } = "";

    public IReadOnlyList<string> AffectedVersions { get; init; } = [];

    public IReadOnlyList<string> AffectedSha256Digests { get; init; } = [];

    public HistoricalCampaign.Severity Severity { get; init; }

    public string CorrectedVersion { get; init; } = "";

    public string CorrectedSha256 { get; init; } = "";
}
