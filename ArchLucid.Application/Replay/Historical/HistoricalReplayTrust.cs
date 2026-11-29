namespace ArchLucid.Application.Replay.Historical;

/// <summary>Supplied independently by an authorized commitment reader, never recovered from an untrusted descriptor.</summary>
public sealed record HistoricalReplayTrust(HistoricalSourceAnchor Source, string? DescriptorSha256);
