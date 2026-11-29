namespace ArchLucid.Application.Analysis;

/// <summary>Positive witness for eligible cross-snapshot path carry-forward.</summary>
internal sealed record SecureNowDependencyReceipt(int Schema, Guid SnapshotId, string Evidence, string Configuration, string Paths)
{
    public string? SettingsSha256 { get; init; }
    public string? AlgorithmSetVersion { get; init; }
    public Guid? PriorSnapshotId { get; init; }
    public string? PriorPathReceiptSha256 { get; init; }
}
