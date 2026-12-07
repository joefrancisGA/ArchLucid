namespace ArchLucid.Application.InfraEvidence.RemediationPortfolio;

/// <summary>
/// Separates dossier recovery receipts from signed execution-boundary rehearsal evidence.
/// </summary>
public static class OperationalPlanTimingRollbackHonesty
{
    /// <summary>
    /// Preflight recovery evidence may satisfy planning-time <c>VerifiedRollbackReadiness</c> only.
    /// It never substitutes for scoped signed rehearsal semantics from
    /// <c>RemediationTimingReadiness.TimingAndRollbackReady</c>.
    /// </summary>
    public static bool RecoveryReceiptMustNotAloneEstablishExecutionReadiness(
        bool dossierRecoveryReceiptEstablished, bool timingAndRollbackReady) =>
        dossierRecoveryReceiptEstablished && !timingAndRollbackReady;
}