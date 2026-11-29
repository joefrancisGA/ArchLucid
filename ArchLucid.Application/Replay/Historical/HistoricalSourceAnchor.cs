namespace ArchLucid.Application.Replay.Historical;

/// <summary>Existing product commitment. It is not necessarily the SHA-256 of any serialized artifact.</summary>
public sealed record HistoricalSourceAnchor(HistoricalRunIdentity Run, string Scheme, Guid SourceRecordId, string CommitmentSha256)
{
    public HistoricalCoverage? RecordedCaptureCoverage { get; init; }
    public string? EvidencePackagePinSha256 { get; init; }
    public string? PolicyPackPinSha256 { get; init; }
}
