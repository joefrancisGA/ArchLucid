namespace ArchLucid.Core.Audit;

/// <summary>
///     INV-003 / TB-954: wire values for audit event types that must fail closed via
///     <see cref="DurableAuditLogRetry.LogOrThrowAsync" /> — never
///     <see cref="DurableAuditLogRetry.TryLogAsync" />.
/// </summary>
/// <remarks>
///     <para>
///         <b>How to add a Required type</b>
///     </para>
///     <list type="number">
///         <item>Add (or reuse) a constant on <see cref="AuditEventTypes" />.</item>
///         <item>Append that constant to <see cref="All" /> below (compile-time reference).</item>
///         <item>
///             Emit the event only through <see cref="DurableAuditLogRetry.LogOrThrowAsync" />
///             (or a helper that calls it). Do not use soft-fail wrappers.
///         </item>
///         <item>
///             Architecture tests in <c>AuditPathClassificationArchitectureTests</c> fail CI if the type
///             appears with <c>TryLogAsync</c> in the same method, or if a <c>LogRequired*</c> helper soft-fails.
///         </item>
///     </list>
///     <para>
///         Informational / telemetry types stay off this list and may use <see cref="DurableAuditLogRetry.TryLogAsync" />
///         (TB-001).
///     </para>
/// </remarks>
public static class RequiredAuditEventTypes
{
    /// <summary>
    ///     Minimum Required set migrated under TB-953 (governance disposition, finalize, identity/SCIM access,
    ///     risk waiver, export attestation).
    /// </summary>
    public static IReadOnlyList<string> All { get; } =
    [
        AuditEventTypes.GovernanceApprovalSubmitted,
        AuditEventTypes.GovernanceApprovalApproved,
        AuditEventTypes.GovernanceApprovalChangesRequested,
        AuditEventTypes.GovernanceApprovalRejected,
        AuditEventTypes.RemediationOperationalPlanReviewDecision,
        AuditEventTypes.GovernanceManifestPromoted,
        AuditEventTypes.GovernanceEnvironmentActivated,
        AuditEventTypes.GovernanceMutationCorrectionRecorded,
        AuditEventTypes.GovernanceSelfApprovalBlocked,
        AuditEventTypes.RunOperatorGovernanceDispositionRecorded,
        AuditEventTypes.RiskExceptionCreated,
        AuditEventTypes.RiskExceptionRevoked,
        AuditEventTypes.RiskExceptionRenewed,
        AuditEventTypes.RiskExceptionExpired,
        AuditEventTypes.ManifestFinalized,
        AuditEventTypes.Run.CommitCompleted,
        AuditEventTypes.IdentityCustomRoleAssigned,
        AuditEventTypes.RoleOverriddenByScim,
        AuditEventTypes.ScimGroupMembershipChanged,
        AuditEventTypes.ArchitectureDocxExportGenerated,
        AuditEventTypes.ArchitectureReviewArchived,
        AuditEventTypes.FindingFeedbackRecorded,
        AuditEventTypes.PreSealFindingConflictAccepted,
        AuditEventTypes.FindingAskConversationPersisted,
        // SecureNow: these audit records are the source of truth for human-entered pilot evidence.
        AuditEventTypes.SecureNowInvestigationEffortInputsRecorded,
        AuditEventTypes.SecureNowPilotPathDispositionRecorded,
        AuditEventTypes.SecureNowQuestionDispositionAnswered,
        AuditEventTypes.SecureNowQuestionDispositionIgnored,
        AuditEventTypes.SecureNowQuestionDispositionReopened,
        AuditEventTypes.OperatorInferredConnectionConfirmed,
        AuditEventTypes.OperatorInferredConnectionDismissed,
        AuditEventTypes.AuthorityCommittedChainPersisted,
        AuditEventTypes.ArchitectureInventorySnapshotBound,
        AuditEventTypes.ArchitectureInventorySnapshotDetached,
        AuditEventTypes.ArchitectureShareGranted,
        AuditEventTypes.ArchitectureShareRevoked,
        AuditEventTypes.ArchitectureRestrictToSharesEnabled,
        AuditEventTypes.ArchitectureRestrictToSharesDisabled,
        AuditEventTypes.DraftIntakeForceOverwriteApplied,
        AuditEventTypes.ArchitectureWorkLeaseAcquired,
        AuditEventTypes.ArchitectureWorkLeaseStolen,
        AuditEventTypes.HistoricalCampaignAdmitted,
        AuditEventTypes.HistoricalCampaignItemCompleted,
        AuditEventTypes.HistoricalCampaignItemEscalated,
        AuditEventTypes.HistoricalIndependentAssuranceCompleted,
        AuditEventTypes.HistoricalRecordedReplayCompleted,
        AuditEventTypes.HistoricalReplayArtifactErased,
        AuditEventTypes.HistoricalReplayArtifactVerifiedForUse,
        AuditEventTypes.AssessmentCorrectionSupersessionRecorded,
        AuditEventTypes.OperationalSafetyPolicyUpdated,
        AuditEventTypes.SecurityDeclaredConnectionCreated,
        AuditEventTypes.SecurityDeclaredConnectionRenewed,
        AuditEventTypes.SecurityDeclaredConnectionRevoked,
        AuditEventTypes.SecurityDeclaredConnectionExpired,
        AuditEventTypes.SecurityAssetAssertionCreated,
        AuditEventTypes.SecurityAssetAssertionRenewed,
        AuditEventTypes.SecurityAssetAssertionRevoked,
        AuditEventTypes.SecurityAssetAssertionExpired,
        AuditEventTypes.OperationalSecurityFindingIngested,
        AuditEventTypes.OperationalSecurityFindingDeduplicated,
        AuditEventTypes.OperationalSecurityExceptionCreated,
        AuditEventTypes.OperationalSecurityExceptionRevoked,
        AuditEventTypes.OperationalSecurityExceptionExpired,
    ];

    /// <summary>
    ///     C# identifier suffixes after <c>AuditEventTypes.</c> for syntax-only architecture scans
    ///     (order matches <see cref="All" />).
    /// </summary>
    public static IReadOnlyList<string> ConstNames { get; } =
    [
        nameof(AuditEventTypes.GovernanceApprovalSubmitted),
        nameof(AuditEventTypes.GovernanceApprovalApproved),
        nameof(AuditEventTypes.GovernanceApprovalChangesRequested),
        nameof(AuditEventTypes.GovernanceApprovalRejected),
        nameof(AuditEventTypes.RemediationOperationalPlanReviewDecision),
        nameof(AuditEventTypes.GovernanceManifestPromoted),
        nameof(AuditEventTypes.GovernanceEnvironmentActivated),
        nameof(AuditEventTypes.GovernanceMutationCorrectionRecorded),
        nameof(AuditEventTypes.GovernanceSelfApprovalBlocked),
        nameof(AuditEventTypes.RunOperatorGovernanceDispositionRecorded),
        nameof(AuditEventTypes.RiskExceptionCreated),
        nameof(AuditEventTypes.RiskExceptionRevoked),
        nameof(AuditEventTypes.RiskExceptionRenewed),
        nameof(AuditEventTypes.RiskExceptionExpired),
        nameof(AuditEventTypes.ManifestFinalized),
        nameof(AuditEventTypes.Run) + "." + nameof(AuditEventTypes.Run.CommitCompleted),
        nameof(AuditEventTypes.IdentityCustomRoleAssigned),
        nameof(AuditEventTypes.RoleOverriddenByScim),
        nameof(AuditEventTypes.ScimGroupMembershipChanged),
        nameof(AuditEventTypes.ArchitectureDocxExportGenerated),
        nameof(AuditEventTypes.ArchitectureReviewArchived),
        nameof(AuditEventTypes.FindingFeedbackRecorded),
        nameof(AuditEventTypes.PreSealFindingConflictAccepted),
        nameof(AuditEventTypes.FindingAskConversationPersisted),
        nameof(AuditEventTypes.SecureNowInvestigationEffortInputsRecorded),
        nameof(AuditEventTypes.SecureNowPilotPathDispositionRecorded),
        nameof(AuditEventTypes.SecureNowQuestionDispositionAnswered),
        nameof(AuditEventTypes.SecureNowQuestionDispositionIgnored),
        nameof(AuditEventTypes.SecureNowQuestionDispositionReopened),
        nameof(AuditEventTypes.OperatorInferredConnectionConfirmed),
        nameof(AuditEventTypes.OperatorInferredConnectionDismissed),
        nameof(AuditEventTypes.AuthorityCommittedChainPersisted),
        nameof(AuditEventTypes.ArchitectureInventorySnapshotBound),
        nameof(AuditEventTypes.ArchitectureInventorySnapshotDetached),
        nameof(AuditEventTypes.ArchitectureShareGranted),
        nameof(AuditEventTypes.ArchitectureShareRevoked),
        nameof(AuditEventTypes.ArchitectureRestrictToSharesEnabled),
        nameof(AuditEventTypes.ArchitectureRestrictToSharesDisabled),
        nameof(AuditEventTypes.DraftIntakeForceOverwriteApplied),
        nameof(AuditEventTypes.ArchitectureWorkLeaseAcquired),
        nameof(AuditEventTypes.ArchitectureWorkLeaseStolen),
        nameof(AuditEventTypes.HistoricalCampaignAdmitted),
        nameof(AuditEventTypes.HistoricalCampaignItemCompleted),
        nameof(AuditEventTypes.HistoricalCampaignItemEscalated),
        nameof(AuditEventTypes.HistoricalIndependentAssuranceCompleted),
        nameof(AuditEventTypes.HistoricalRecordedReplayCompleted),
        nameof(AuditEventTypes.HistoricalReplayArtifactErased),
        nameof(AuditEventTypes.HistoricalReplayArtifactVerifiedForUse),
        nameof(AuditEventTypes.AssessmentCorrectionSupersessionRecorded),
        nameof(AuditEventTypes.OperationalSafetyPolicyUpdated),
        nameof(AuditEventTypes.SecurityDeclaredConnectionCreated),
        nameof(AuditEventTypes.SecurityDeclaredConnectionRenewed),
        nameof(AuditEventTypes.SecurityDeclaredConnectionRevoked),
        nameof(AuditEventTypes.SecurityDeclaredConnectionExpired),
        nameof(AuditEventTypes.SecurityAssetAssertionCreated),
        nameof(AuditEventTypes.SecurityAssetAssertionRenewed),
        nameof(AuditEventTypes.SecurityAssetAssertionRevoked),
        nameof(AuditEventTypes.SecurityAssetAssertionExpired),
        nameof(AuditEventTypes.OperationalSecurityFindingIngested),
        nameof(AuditEventTypes.OperationalSecurityFindingDeduplicated),
        nameof(AuditEventTypes.OperationalSecurityExceptionCreated),
        nameof(AuditEventTypes.OperationalSecurityExceptionRevoked),
        nameof(AuditEventTypes.OperationalSecurityExceptionExpired),
    ];

    public static bool IsRequired(string? eventType)
    {
        if (string.IsNullOrWhiteSpace(eventType))
            return false;

        string normalized = eventType.Trim();

        for (int i = 0; i < All.Count; i++)
        {
            if (string.Equals(All[i], normalized, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }
}
