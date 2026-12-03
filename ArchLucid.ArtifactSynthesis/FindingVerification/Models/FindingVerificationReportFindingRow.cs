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

    // Legacy property name: the formatter identifies whether the method is actually independent.
    public string? IndependentVerification { get; init; }

    public required string TraceText
    {
        get;
        init;
    }
}
