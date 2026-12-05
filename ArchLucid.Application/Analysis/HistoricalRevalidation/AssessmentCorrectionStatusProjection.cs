using ArchLucid.Core.Analysis.HistoricalRevalidation;

namespace ArchLucid.Application.Analysis.HistoricalRevalidation;

/// <summary>Read-side original versus corrected status without mutating sealed history (FND-110).</summary>
public static class AssessmentCorrectionStatusProjection
{
    public enum DisplayState
    {
        OriginalSealed,
        InvestigationPending,
        AuthoritativeCorrected,
        ConfirmedInvalid,
        Ambiguous,
        Unverified,
    }

    public sealed record View(
        Guid OriginalAssessmentId,
        Guid? AuthoritativeAssessmentId,
        DisplayState State,
        IReadOnlyList<AssessmentCorrectionSupersession> History);

    public static View Project(
        Guid originalAssessmentId,
        string originalDescriptorSha256,
        IReadOnlyList<AssessmentCorrectionSupersession> supersessions,
        bool coverageComplete)
    {
        ArgumentNullException.ThrowIfNull(supersessions);

        if (!coverageComplete || originalAssessmentId == Guid.Empty || !IsDigest(originalDescriptorSha256))
            return new(originalAssessmentId, null, DisplayState.Unverified, Array.Empty<AssessmentCorrectionSupersession>());

        List<AssessmentCorrectionSupersession> scoped = supersessions
            .Where(row => row.OriginalAssessmentId == originalAssessmentId)
            .OrderBy(row => row.RecordedAtUtc)
            .ThenBy(row => row.SupersessionId)
            .ToList();

        if (scoped.Count == 0)
            return new(originalAssessmentId, null, DisplayState.OriginalSealed, scoped);

        AssessmentCorrectionSupersession? pending = scoped.LastOrDefault(row =>
            row.InvestigationState == AssessmentCorrectionInvestigationState.InvestigationPending);
        if (pending is not null && scoped.All(row =>
                row.InvestigationState != AssessmentCorrectionInvestigationState.ApprovedSuccessor))
            return new(originalAssessmentId, pending.CorrectedAssessmentId, DisplayState.InvestigationPending, scoped);

        List<AssessmentCorrectionSupersession> approved = scoped
            .Where(row => row.InvestigationState == AssessmentCorrectionInvestigationState.ApprovedSuccessor
                && row.SupersessionApprovalId is Guid approval && approval != Guid.Empty)
            .ToList();

        if (approved.Count == 0)
        {
            AssessmentCorrectionSupersession? invalid = scoped.LastOrDefault(row =>
                row.InvestigationState == AssessmentCorrectionInvestigationState.ConfirmedInvalidity);

            if (invalid is not null)
                return new(originalAssessmentId, null, DisplayState.ConfirmedInvalid, scoped);

            return new(originalAssessmentId, null, DisplayState.InvestigationPending, scoped);
        }

        if (approved.Count != 1)
            return new(originalAssessmentId, null, DisplayState.Ambiguous, scoped);

        AssessmentCorrectionSupersession successor = approved[0];
        if (!IsDigest(successor.OriginalDescriptorSha256)
            || !string.Equals(successor.OriginalDescriptorSha256, originalDescriptorSha256, StringComparison.OrdinalIgnoreCase)
            || !IsDigest(successor.CorrectedOutputSha256)
            || successor.CorrectedAssessmentId == Guid.Empty)
            return new(originalAssessmentId, null, DisplayState.Unverified, scoped);

        return new(originalAssessmentId, successor.CorrectedAssessmentId, DisplayState.AuthoritativeCorrected, scoped);
    }

    private static bool IsDigest(string? value) => value is { Length: 64 } && value.All(Uri.IsHexDigit);
}