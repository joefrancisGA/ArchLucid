using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Findings;
using ArchLucid.Decisioning.Governance.PolicyPacks;
using ArchLucid.Decisioning.Models;

using Disposition = ArchLucid.Contracts.Findings.FindingDisposition;

namespace ArchLucid.Application.Governance;

/// <summary>
///     Shared severity-threshold evaluation used by <see cref = "PreCommitGovernanceGate"/> and policy-pack dry-runs.
/// </summary>
public static class PreCommitGateEvaluator
{
    /// <summary>
    ///     Evaluates persisted <see cref = "PolicyPackAssignment"/> enforcement against findings (production gate).
    /// </summary>
    public static PreCommitGateResult EvaluateForAssignment(
        IReadOnlyList<Finding> findings,
        PolicyPackAssignment enforcing,
        PreCommitGovernanceGateOptions options,
        IReadOnlyDictionary<string, Disposition>? latestDispositionsByFindingId = null,
        IReadOnlySet<string>? conditionalLifecycleSuppressedFindingIds = null)
    {
        ArgumentNullException.ThrowIfNull(findings);
        ArgumentNullException.ThrowIfNull(enforcing);
        ArgumentNullException.ThrowIfNull(options);

        return Evaluate(
            findings,
            enforcing.BlockCommitOnCritical,
            enforcing.BlockCommitMinimumSeverity,
            enforcing.PolicyPackId.ToString("N"),
            options.WarnOnlySeverities,
            latestDispositionsByFindingId,
            conditionalLifecycleSuppressedFindingIds);
    }

    /// <summary>Evaluates every enabled enforcing assignment; any blocking policy wins.</summary>
    public static PreCommitGateResult EvaluateAllAssignments(
        IReadOnlyList<Finding> findings,
        IReadOnlyList<PolicyPackAssignment> assignments,
        PreCommitGovernanceGateOptions options,
        IReadOnlyDictionary<string, Disposition>? latestDispositionsByFindingId = null,
        IReadOnlySet<string>? conditionalLifecycleSuppressedFindingIds = null)
    {
        ArgumentNullException.ThrowIfNull(findings);
        ArgumentNullException.ThrowIfNull(assignments);
        ArgumentNullException.ThrowIfNull(options);

        PreCommitGateResult? firstWarning = null;

        foreach (PolicyPackAssignment assignment in assignments
                     .Where(static a => a.IsEnabled && (a.BlockCommitOnCritical || a.BlockCommitMinimumSeverity.HasValue))
                     .OrderByDescending(static a => a.AssignedUtc))
        {
            PreCommitGateResult result = EvaluateForAssignment(
                findings, assignment, options, latestDispositionsByFindingId, conditionalLifecycleSuppressedFindingIds);

            if (result.Blocked)
                return result;

            if (result.WarnOnly)
                firstWarning ??= result;
        }

        return firstWarning ?? PreCommitGateResult.Allowed();
    }

    /// <summary>
    ///     Evaluates proposed enforcement flags against findings (dry-run / what-if).
    /// </summary>
    public static PreCommitGateResult Evaluate(
        IReadOnlyList<Finding> findings,
        bool blockCommitOnCritical,
        int? blockCommitMinimumSeverity,
        string policyPackIdLabel,
        string[]? warnOnlySeverities,
        IReadOnlyDictionary<string, Disposition>? latestDispositionsByFindingId = null,
        IReadOnlySet<string>? conditionalLifecycleSuppressedFindingIds = null)
    {
        ArgumentNullException.ThrowIfNull(findings);
        ArgumentException.ThrowIfNullOrWhiteSpace(policyPackIdLabel);

        int? minimumSeverity =
            PreCommitGateThresholdParser.TryCoerceDefinedSeverityOrdinal(blockCommitMinimumSeverity);

        if (blockCommitMinimumSeverity.HasValue && !minimumSeverity.HasValue && !blockCommitOnCritical)
            return new PreCommitGateResult
            {
                Blocked = true,
                Reason = $"Commit blocked: policy pack '{policyPackIdLabel}' has an invalid minimum severity ordinal."
            };

        // An invalid optional minimum cannot disable an explicitly enabled critical gate.
        // When critical enforcement is off, the invalid policy fails closed above.

        if (!blockCommitOnCritical && !minimumSeverity.HasValue)
            return PreCommitGateResult.Allowed();

        int effectiveMinSeverity = minimumSeverity ?? (int)FindingSeverity.Critical;

        List<string> blockingIds = latestDispositionsByFindingId is null
            ? findings
                .Where(static f => !f.IsMuted && f.EnforcementTier != FindingEnforcementTier.Advisory)
                .Where(f => !PreFinalizeActiveFindingCounter.IsConditionalLifecycleSuppressed(
                    f,
                    conditionalLifecycleSuppressedFindingIds))
                .Where(f => (int)f.Severity >= effectiveMinSeverity)
                .Select(static f => f.FindingId)
                .ToList()
            : findings
                .Where(f => PreFinalizeActiveFindingCounter.IsBlockingForPreCommitGate(
                    f,
                    effectiveMinSeverity,
                    latestDispositionsByFindingId,
                    conditionalLifecycleSuppressedFindingIds))
                .Select(static f => f.FindingId)
                .ToList();

        if (blockingIds.Count == 0)
            return PreCommitGateResult.Allowed();
        string severityLabel = Enum.GetName(typeof(FindingSeverity), effectiveMinSeverity)!;

        if (!IsWarnOnlySeverity(severityLabel, warnOnlySeverities))
            return new PreCommitGateResult
            {
                Blocked = true,
                Reason = $"{blockingIds.Count} {severityLabel}+ finding(s) block commit per policy pack assignment (pack {policyPackIdLabel}).",
                BlockingFindingIds = blockingIds,
                PolicyPackId = policyPackIdLabel,
                MinimumBlockingSeverity = effectiveMinSeverity
            };
        string warningMessage = $"{blockingIds.Count} {severityLabel}+ finding(s) detected per policy pack (pack {policyPackIdLabel}) — warn only.";
        return new PreCommitGateResult
        {
            Blocked = false,
            WarnOnly = true,
            Reason = warningMessage,
            BlockingFindingIds = blockingIds,
            PolicyPackId = policyPackIdLabel,
            MinimumBlockingSeverity = effectiveMinSeverity,
            Warnings = [warningMessage]
        };
    }

    private static bool IsWarnOnlySeverity(string severityLabel, string[]? warnOnly)
    {
        if (warnOnly is null || warnOnly.Length == 0)
            return false;
        return warnOnly.Any(w => string.Equals(w, severityLabel, StringComparison.OrdinalIgnoreCase));
    }
}
