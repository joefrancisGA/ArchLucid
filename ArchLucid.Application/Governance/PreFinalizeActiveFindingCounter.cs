using ArchLucid.Contracts.Findings;

using Disposition = ArchLucid.Contracts.Findings.FindingDisposition;

namespace ArchLucid.Application.Governance;

/// <summary>
///     Counts snapshot findings that still block pre-finalize severity checklist items — aligned with risk-register
///     closed dispositions (<see cref="ArchLucid.Persistence.Governance.ArchitectureRiskRegisterReader" />).
/// </summary>
internal static class PreFinalizeActiveFindingCounter
{
    internal static int Count(
        IReadOnlyList<Finding> findings,
        FindingSeverity severity,
        IReadOnlyDictionary<string, Disposition> latestDispositionsByFindingId,
        IReadOnlySet<string>? conditionalLifecycleSuppressedFindingIds = null)
    {
        ArgumentNullException.ThrowIfNull(findings);
        ArgumentNullException.ThrowIfNull(latestDispositionsByFindingId);

        return findings.Count(finding =>
            IsActiveForChecklist(finding, severity, latestDispositionsByFindingId, conditionalLifecycleSuppressedFindingIds));
    }

    internal static bool IsActiveForChecklist(
        Finding finding,
        FindingSeverity severity,
        IReadOnlyDictionary<string, Disposition> latestDispositionsByFindingId,
        IReadOnlySet<string>? conditionalLifecycleSuppressedFindingIds = null)
    {
        ArgumentNullException.ThrowIfNull(finding);
        ArgumentNullException.ThrowIfNull(latestDispositionsByFindingId);

        if (IsConditionalLifecycleSuppressed(finding, conditionalLifecycleSuppressedFindingIds))
            return false;

        if (finding.IsMuted)
            return false;

        if (finding.Severity != severity)
            return false;

        if (finding.EnforcementTier == FindingEnforcementTier.Advisory)
            return false;

        if (string.IsNullOrWhiteSpace(finding.FindingId))
            return true;

        if (!latestDispositionsByFindingId.TryGetValue(finding.FindingId.Trim(), out Disposition disposition))
            return true;

        return !IsClosedForRiskRegister(disposition);
    }

    internal static bool IsClosedForRiskRegister(Disposition disposition) =>
        disposition is Disposition.Remediated or Disposition.RejectedAsNotApplicable;

    internal static bool IsBlockingForPreCommitGate(
        Finding finding,
        int effectiveMinimumSeverity,
        IReadOnlyDictionary<string, Disposition> latestDispositionsByFindingId,
        IReadOnlySet<string>? conditionalLifecycleSuppressedFindingIds = null)
    {
        ArgumentNullException.ThrowIfNull(finding);
        ArgumentNullException.ThrowIfNull(latestDispositionsByFindingId);

        if (IsConditionalLifecycleSuppressed(finding, conditionalLifecycleSuppressedFindingIds))
            return false;

        if (finding.IsMuted)
            return false;

        if (finding.EnforcementTier == FindingEnforcementTier.Advisory)
            return false;

        if ((int)finding.Severity < effectiveMinimumSeverity)
            return false;

        if (string.IsNullOrWhiteSpace(finding.FindingId))
            return true;

        if (!latestDispositionsByFindingId.TryGetValue(finding.FindingId.Trim(), out Disposition disposition))
            return true;

        return !IsClosedForRiskRegister(disposition);
    }

    internal static bool IsConditionalLifecycleSuppressed(
        Finding finding,
        IReadOnlySet<string>? conditionalLifecycleSuppressedFindingIds)
    {
        ArgumentNullException.ThrowIfNull(finding);

        if (conditionalLifecycleSuppressedFindingIds is null || conditionalLifecycleSuppressedFindingIds.Count == 0)
            return false;

        if (string.IsNullOrWhiteSpace(finding.FindingId))
            return false;

        return conditionalLifecycleSuppressedFindingIds.Contains(finding.FindingId.Trim());
    }
}
