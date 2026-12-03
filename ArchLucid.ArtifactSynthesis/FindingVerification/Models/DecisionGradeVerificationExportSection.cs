namespace ArchLucid.ArtifactSynthesis.FindingVerification.Models;

/// <summary>
///     Optional buyer section. Omitted by the renderer when the export did not compute verification.
/// </summary>
public sealed class DecisionGradeVerificationExportSection
{
    public required string EvidenceBasis
    {
        get;
        init;
    }

    public required bool VerificationPassExists
    {
        get;
        init;
    }

    public required int IndependentlyVerifiedCount
    {
        get;
        init;
    }

    public required int TotalDecisionGradeFindings
    {
        get;
        init;
    }

    public required IReadOnlyList<string> FindingLines
    {
        get;
        init;
    }
}
