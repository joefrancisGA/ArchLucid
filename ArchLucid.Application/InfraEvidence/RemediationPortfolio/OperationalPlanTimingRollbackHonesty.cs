namespace ArchLucid.Application.InfraEvidence.RemediationPortfolio;

/// <summary>
/// Separates dossier recovery receipts from signed execution-boundary rehearsal evidence.
/// </summary>
public static class OperationalPlanTimingRollbackHonesty
{
    /// <summary>
    /// True when a dossier recovery receipt is established but
    /// <c>RemediationTimingReadiness.TimingAndRollbackReady</c> is still false.
    /// Preflight recovery evidence may satisfy planning-time <c>VerifiedRollbackReadiness</c> only;
    /// it never substitutes for scoped signed rehearsal semantics.
    /// </summary>
    public static bool RecoveryReceiptEstablishedButExecutionNotReady(
        bool dossierRecoveryReceiptEstablished, bool timingAndRollbackReady) =>
        dossierRecoveryReceiptEstablished && !timingAndRollbackReady;
}
