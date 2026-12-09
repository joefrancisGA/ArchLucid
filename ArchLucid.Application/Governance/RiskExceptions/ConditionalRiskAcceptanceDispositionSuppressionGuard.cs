namespace ArchLucid.Application.Governance;

/// <summary>Blocks disposition mutations that conflict with FND-138 lifecycle suppression.</summary>
public static class ConditionalRiskAcceptanceDispositionSuppressionGuard
{
    public const string BlockedDispositionMessage =
        "Cannot record this disposition while conditional risk acceptance lifecycle suppresses the finding. "
        + "Record remediated or rejected as not applicable, or resolve the active waiver and reconsideration path first.";

    public static void EnsureDispositionAllowed(
        ConditionalRiskAcceptanceFindingSuppressionState state,
        ArchLucid.Contracts.Findings.FindingDisposition disposition)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (!state.IsSuppressed)
            return;

        if (disposition is ArchLucid.Contracts.Findings.FindingDisposition.Remediated
            or ArchLucid.Contracts.Findings.FindingDisposition.RejectedAsNotApplicable)
            return;

        throw new ArgumentException(BlockedDispositionMessage, nameof(disposition));
    }
}