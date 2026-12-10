using ArchLucid.Contracts.Findings;

namespace ArchLucid.ArtifactSynthesis.FindingVerification.Models;

public sealed class FindingVerificationReportFindingRow
{
    public required string FindingId
    {
        get;
        init;
    }

    public string? Title
    {
        get;
        init;
    }

    public string? Severity
    {
        get;
        init;
    }

    public required string Status
    {
        get;
        init;
    }

    // Legacy property name: used to store verification provenance text emitted by various
    // verification methods (e.g., self-check, human adjudication, and/or independence qualifiers),
    // not solely an indicator of independence.
    public string? IndependentVerification { get; init; }

    /// <summary>Bound scoped producer records copied into machine-readable export sections.</summary>
    public IReadOnlyList<FindingVerificationProvenance>? VerificationProvenance { get; init; }

    /// <summary>Human-readable deterministic evidence beside the finding for standalone Word review.</summary>
    public string? StandaloneEvidenceSentence { get; init; }

    public required string TraceText
    {
        get;
        init;
    }
}
