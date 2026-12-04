namespace ArchLucid.Contracts.Findings;

/// <summary>Shared stored hold vocabulary. No marker is not evidence of temporal coherence.</summary>
public static class FindingTemporalConclusionHold
{
    public const string PropertyKey = "Evidence.TemporalConclusionHold.v1";
    public const string Unknown = "unknown";
    public const string Incompatible = "incompatible";

    public static string NormalizePresentMarker(string? value) => value == Incompatible ? Incompatible : Unknown;

    public static string? Read(Finding finding) => finding.Properties.TryGetValue(PropertyKey, out string? value)
        ? NormalizePresentMarker(value) : null;
}
