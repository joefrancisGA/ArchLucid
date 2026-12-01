using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Drafts;
using ArchLucid.Core.Decisioning;
using ArchLucid.Decisioning.Feasibility;

namespace ArchLucid.Application.Drafts;

/// <summary>Builds admission API responses and evaluates semantic redirect disposition.</summary>
internal static class DraftAdmissionResponseComposer
{
    public static async Task<DraftAdmissionEvaluation?> TrySemanticRedirectAsync(
        IDraftSemanticAdmissionEvaluator semanticAdmissionEvaluator,
        DraftRequestDocument document,
        CancellationToken cancellationToken)
    {
        DraftSemanticAdmissionEvaluation semantic =
            await semanticAdmissionEvaluator.EvaluateAsync(document, cancellationToken);

        if (semantic.Disposition is DraftSemanticAdmissionDispositionKind.Admitted
            or DraftSemanticAdmissionDispositionKind.EvaluatorUnavailable)
        {
            return null;
        }

        return new DraftAdmissionEvaluation
        {
            Admitted = false,
            RedirectReason = semantic.RedirectReason,
        };
    }

    public static DraftAdmissionResponse BuildAdmissionResponse(
        FeasibilityVerdictBuilder feasibilityVerdictBuilder,
        DraftRequestResponse draft,
        bool admitted,
        string? redirectReason,
        QuestionSelectionResult? selection = null)
    {
        FeasibilityVerdict verdict = admitted
            ? feasibilityVerdictBuilder.Feasible(
                "Draft contains sufficient designable intent for admission. Admission does not finalize an architecture package.",
                draft.Document.TransparencyTrail)
            : feasibilityVerdictBuilder.FromIntakeRedirect(
                redirectReason ?? "Draft redirected.",
                draft.Document.TransparencyTrail,
                "Draft does not yet meet minimum designable-intent requirements. Redirect is not a sealed review record.");

        return new DraftAdmissionResponse
        {
            Admitted = admitted,
            Status = draft.Status,
            RedirectReason = redirectReason,
            Draft = draft,
            PendingMustQuestions = selection?.PendingMustQuestions ?? [],
            RequiredMustQuestionKeys = selection?.RequiredMustQuestionKeys
                ?? draft.Document.RequiredMustQuestionKeys,
            Verdict = verdict,
        };
    }

    public static List<string> ExtractAllMustQuestionKeys(QuestionSelectionResult selection)
    {
        ArgumentNullException.ThrowIfNull(selection);

        return selection.AllQuestions
            .Where(static question => question.Tier == ElicitationQuestionTier.Must)
            .Select(static question => question.QuestionKey)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
