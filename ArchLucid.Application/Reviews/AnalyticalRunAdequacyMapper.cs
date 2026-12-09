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

    private static AnalyticalStoppingOutcome MapStop(ReviewWorkStop stop) => stop switch
    {
        ReviewWorkStop.Completed => AnalyticalStoppingOutcome.Completed,
        ReviewWorkStop.BudgetExhausted => AnalyticalStoppingOutcome.BudgetExhausted,
        ReviewWorkStop.Cancelled => AnalyticalStoppingOutcome.Cancelled,
        ReviewWorkStop.EvidenceUnavailable => AnalyticalStoppingOutcome.EvidenceUnavailable,
        _ => throw new ArgumentOutOfRangeException(nameof(stop)),
    };
}