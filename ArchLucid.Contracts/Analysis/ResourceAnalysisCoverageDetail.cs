namespace ArchLucid.Contracts.Analysis;

/// <summary>Versioned projection of verified execution for one recorded inventory slice, not the whole environment.</summary>
public sealed record ResourceAnalysisCoverageDetail(
    int Schema, string State, Guid EvidenceArtifactId, IReadOnlyDictionary<string, int> Counts,
    int OmittedRows, IReadOnlyList<ResourceAnalysisCoverageRow> Rows);
