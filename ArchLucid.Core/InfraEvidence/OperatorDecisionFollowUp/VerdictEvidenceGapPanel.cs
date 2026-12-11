using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;

namespace ArchLucid.Core.InfraEvidence.OperatorDecisionFollowUp;

/// <summary>FND-222 — verdict-level evidence gap presentation.</summary>
public static class VerdictEvidenceGapPanel
{
    public const string PresentationIncompleteCollection = "incomplete-collection";
    public const string PresentationPermissionDenied = "permission-denied";
    public const string PresentationUnsupported = "unsupported";
    public const string PresentationStale = "stale-observation";
    public const string PresentationAssessedNoPath = "assessed-no-applicable-path";
    public const string PresentationUnknownDenominator = "unknown-denominator";

    public sealed record VerdictRef(string ClaimId, string AssetScope, string? CollectionObservedUtc);

    public sealed record Panel(
        VerdictRef Verdict,
        string Presentation,
        string MissingEvidence,
        string ReadOnlyNextStep,
        bool ClaimsAbsence);

    public static Panel Build(VerdictRef verdict, ResourceAnalysisCoverage.Cell cell)
    {
        ArgumentNullException.ThrowIfNull(verdict);
        ArgumentNullException.ThrowIfNull(cell);

        string presentation = MapPresentation(verdict, cell);
        string missing = DescribeMissing(cell);
        string nextStep = DescribeNextStep(cell);
        bool claimsAbsence = cell.State == ResourceAnalysisCoverage.State.EvaluatedWithoutFindings
            && cell.Reason == ResourceAnalysisCoverage.Reason.VerifiedEvaluation;

        return new(verdict, presentation, missing, nextStep, claimsAbsence);
    }

    public static IReadOnlyList<Panel> BuildForIngressScope(
        IReadOnlyList<(VerdictRef Verdict, ResourceAnalysisCoverage.Cell Cell)> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        List<Panel> panels = [];
        foreach ((VerdictRef verdict, ResourceAnalysisCoverage.Cell cell) in rows)
            panels.Add(Build(verdict, cell));

        return panels;
    }

    private static string MapPresentation(VerdictRef verdict, ResourceAnalysisCoverage.Cell cell)
    {
        if (cell.Reason == ResourceAnalysisCoverage.Reason.PermissionDenied)
            return PresentationPermissionDenied;

        if (cell.Reason is ResourceAnalysisCoverage.Reason.IncompleteCollection
            or ResourceAnalysisCoverage.Reason.MissingEvidence
            or ResourceAnalysisCoverage.Reason.ExecutionPartial)
            return PresentationIncompleteCollection;

        if (cell.State == ResourceAnalysisCoverage.State.Unsupported
            || cell.Reason == ResourceAnalysisCoverage.Reason.CapabilityUnsupported)
            return PresentationUnsupported;

        if (cell.State == ResourceAnalysisCoverage.State.EvaluatedWithoutFindings
            && cell.Reason == ResourceAnalysisCoverage.Reason.VerifiedEvaluation)
            return PresentationAssessedNoPath;

        if (cell.State == ResourceAnalysisCoverage.State.Unknown
            || cell.Reason == ResourceAnalysisCoverage.Reason.ApplicabilityUnknown)
            return PresentationUnknownDenominator;

        if (cell.State == ResourceAnalysisCoverage.State.NotApplicable)
            return PresentationAssessedNoPath;

        return PresentationIncompleteCollection;
    }

    private static string DescribeMissing(ResourceAnalysisCoverage.Cell cell) =>
        cell.Reason switch
        {
            ResourceAnalysisCoverage.Reason.PermissionDenied => "Reader permission was denied for the scoped resource evidence.",
            ResourceAnalysisCoverage.Reason.IncompleteCollection => "Collection stopped before required ingress path evidence was captured.",
            ResourceAnalysisCoverage.Reason.MissingEvidence => "Required ingress path receipts were not bound to this capture.",
            ResourceAnalysisCoverage.Reason.CapabilityUnsupported => "This resource type is not supported for the ingress verdict dimension.",
            ResourceAnalysisCoverage.Reason.ApplicabilityUnknown => "Resource membership in the assessed scope is unknown.",
            ResourceAnalysisCoverage.Reason.VerifiedEvaluation => "No applicable modeled ingress path was found within assessed scope.",
            _ => "Evidence is insufficient to support a clear ingress verdict.",
        };

    private static string DescribeNextStep(ResourceAnalysisCoverage.Cell cell) =>
        cell.Reason switch
        {
            ResourceAnalysisCoverage.Reason.PermissionDenied =>
                "Grant scoped Reader access on the affected subscription and rerun collection on a new capture.",
            ResourceAnalysisCoverage.Reason.IncompleteCollection or ResourceAnalysisCoverage.Reason.MissingEvidence =>
                "Complete the ingress path list receipt on the same monitored subscription boundary.",
            ResourceAnalysisCoverage.Reason.CapabilityUnsupported =>
                "Treat as unsupported for this verdict; do not infer pass or fail from absence.",
            ResourceAnalysisCoverage.Reason.ApplicabilityUnknown =>
                "Refresh inventory membership before interpreting path lists.",
            _ => "Review the scoped capture binding before comparing path visibility.",
        };
}