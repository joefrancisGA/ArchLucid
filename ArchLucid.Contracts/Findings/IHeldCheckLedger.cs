namespace ArchLucid.Contracts.Findings;

/// <summary>
///     Collects missing-input attribution when engines fail closed (DX-52).
///     Null on golden harness contexts so distribution stays unchanged.
/// </summary>
public interface IHeldCheckLedger
{
    void Record(string engineType, HeldCheckInputCode inputCode);

    IReadOnlyList<HeldCheckLedgerRollupEntry> BuildRollup();

    void RecordResourceCoverageGap() { }

    bool HasResourceCoverageGap => false;

    ArchLucid.Contracts.Analysis.ResourceAnalysisCoverageDetail? ResourceCoverage => null;

    void RecordResourceCoverage(ArchLucid.Contracts.Analysis.ResourceAnalysisCoverageDetail coverage) { }

    [System.Text.Json.Serialization.JsonIgnore]
    RecordedResourceContradictions? ResourceContradictions => null;

    void RecordResourceCoverage(ArchLucid.Contracts.Analysis.ResourceAnalysisCoverageDetail coverage,
        RecordedResourceContradictions? contradictions) => RecordResourceCoverage(coverage);
}
