namespace ArchLucid.Application.Runs.Finalization;

/// <summary>
///     Exact copy of the UI scorecard messages (<c>finalize-quality-scorecard.ts</c>) so a direct API caller sees
///     the same wording as the Finalize button.
/// </summary>
public static class FinalizeQualityScorecardBlockedReasonFormatter
{
    public static string BlockingFindings(int count)
    {
        string noun = count == 1 ? "finding" : "findings";

        return $"{count} unresolved blocking {noun} still {Need(count)} disposition.";
    }

    public static string UncoveredMandatoryRequirements(int count)
    {
        return $"{count} mandatory requirement{Plural(count)} {(count == 1 ? "lacks" : "lack")} a design decision.";
    }

    public static string MissingRequiredCapabilities(int count)
    {
        string verb = count == 1 ? "y lacks" : "ies lack";

        return $"{count} required capabilit{verb} topology evidence on the context graph.";
    }

    public static string OpenCannotDetermine(int count)
    {
        return $"{count} open question{Plural(count)} still {Need(count)} answers before the package is defensible.";
    }

    public static string OpenVerifyHypotheses(int count)
    {
        string findings = count == 1 ? "finding" : "findings";
        string objectPronoun = count == 1 ? "it" : "them";

        return $"{count} hypothesis {findings} still {Need(count)} evidence before treating {objectPronoun} as publishable fact.";
    }

    public static string OpenDeferred(int count)
    {
        string findings = count == 1 ? "finding" : "findings";

        return $"{count} deferred {findings} still {Need(count)} revisit before finalize.";
    }

    public static string OpenContradictions(int count)
    {
        string findings = count == 1 ? "finding" : "findings";

        return $"{count} contradiction {findings} still {Need(count)} reconciliation before finalize.";
    }

    public static string UnverifiedAssumptions(int count)
    {
        return $"{count} unverified assumption{(count == 1 ? " remains" : "s remain")} — confirm or caveat existential ones before finalize.";
    }

    public static string LowExtractionConfidence(int count)
    {
        return $"{count} critical model field{Plural(count)} {(count == 1 ? "was" : "were")} extracted with low confidence — caveat or re-ingest before sponsor export.";
    }

    public static string UnresolvedHighSeverityDispositions(int count)
    {
        string noun = count == 1 ? "finding" : "findings";

        return $"{count} high-severity {noun} still {Need(count)} an accepted-risk disposition or decision-register row before finalize.";
    }

    public static string ExistentialAssumptions(int count) =>
        $"{count} existential assumption{Plural(count)} still {Need(count)} confirmation before finalize.";

    private static string Need(int count) => count == 1 ? "needs" : "need";

    private static string Plural(int count)
    {
        return count == 1 ? string.Empty : "s";
    }
}
