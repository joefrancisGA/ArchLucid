using ArchLucid.Contracts.InfraEvidence;

namespace ArchLucid.Application.Reviews;

/// <summary>FND-161: maps bounded review receipts to cross-product adequacy contracts.</summary>
internal static class AnalyticalRunAdequacyMapper
{
    internal static AnalyticalRunAdequacy FromReceipt(ReviewWorkReceipt receipt)
    {
        ArgumentNullException.ThrowIfNull(receipt);

        return new AnalyticalRunAdequacy(
            receipt.InputRevision,
            receipt.RulesRevision,
            MapMode(receipt.Mode),
            MapStop(receipt.Stop),
            receipt.AllRequiredEvidenceVerified,
            receipt.CanSupportFinalVerdict);
    }

    private static AnalyticalEvaluationMode MapMode(ReviewWorkMode mode) => mode switch
    {
        ReviewWorkMode.Exact => AnalyticalEvaluationMode.Exact,
        ReviewWorkMode.Approximate => AnalyticalEvaluationMode.Approximate,
        _ => throw new ArgumentOutOfRangeException(nameof(mode)),
    };

    private static AnalyticalStoppingOutcome MapStop(ReviewWorkStop stop)
    {
        switch (stop)
        {
            case ReviewWorkStop.Completed:
                return AnalyticalStoppingOutcome.Completed;

            case ReviewWorkStop.BudgetExhausted:
                return AnalyticalStoppingOutcome.BudgetExhausted;

            case ReviewWorkStop.Cancelled:
                return AnalyticalStoppingOutcome.Cancelled;

            case ReviewWorkStop.EvidenceUnavailable:
                return AnalyticalStoppingOutcome.EvidenceUnavailable;

            default:
                // Avoid losing the ability to emit a stable adequacy contract if ReviewWorkStop
                // introduces (or already contains) a step-limit stop reason.
                // We intentionally map by name so this file does not require the enum member
                // to exist at compile time.
                return stop.ToString() switch
                {
                    nameof(AnalyticalStoppingOutcome.StepLimitReached) => AnalyticalStoppingOutcome.StepLimitReached,
                    // Optional alias to be resilient to slightly different naming.
                    "StepLimit" => AnalyticalStoppingOutcome.StepLimitReached,
                    _ => throw new ArgumentOutOfRangeException(nameof(stop)),
                };
        }
    }
}