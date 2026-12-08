namespace ArchLucid.Core.Audit;

// Infrastructure-evidence plane: Azure inventory snapshots, audit catalogs, tenant branding.
public static partial class AuditEventTypes
{
    /// <summary>Pending Azure inventory snapshot header created for an extractor package.</summary>
    public const string AzureInventorySnapshotCreated = "AzureInventorySnapshot.Created";

    /// <summary>Azure inventory snapshot header creation failed after package ingest.</summary>
    public const string AzureInventorySnapshotFailed = "AzureInventorySnapshot.Failed";

    /// <summary>Operator deleted an Azure inventory snapshot and its derived IE-plane rows.</summary>
    public const string AzureInventorySnapshotDeleted = "AzureInventorySnapshot.Deleted";

    /// <summary>Operator requested an on-demand SecureNow collection run.</summary>
    public const string SecureNowCollectionRunTriggered = "SecureNowCollectionRun.Triggered";

    /// <summary>Versioned audit framework catalog imported for a tenant.</summary>
    public const string AuditFrameworkImported = "AuditFramework.Imported";

    /// <summary>Tenant branding profile created or updated.</summary>
    public const string TenantBrandingProfileChanged = "TenantBrandingProfile.Changed";

    /// <summary>Tenant branding draft activated for operator surfaces and exports.</summary>
    public const string TenantBrandingProfileActivated = "TenantBrandingProfile.Activated";

    /// <summary>Tenant branding reverted to ArchLucid product defaults.</summary>
    public const string TenantBrandingProfileReverted = "TenantBrandingProfile.Reverted";

    /// <summary>Tenant brand asset uploaded (SVG/PNG/JPEG).</summary>
    public const string TenantBrandAssetUploaded = "TenantBrandAsset.Uploaded";

    /// <summary>Operational security finding ingested or updated from an external source.</summary>
    public const string OperationalSecurityFindingIngested = "OperationalSecurityFinding.Ingested";

    /// <summary>Operational security finding re-ingested with an identical payload (deduplicated).</summary>
    public const string OperationalSecurityFindingDeduplicated = "OperationalSecurityFinding.Deduplicated";

    /// <summary>Operational security exception created for a finding, pattern, or cloud resource.</summary>
    public const string OperationalSecurityExceptionCreated = "OperationalSecurityException.Created";

    /// <summary>Operational security exception revoked before expiration.</summary>
    public const string OperationalSecurityExceptionRevoked = "OperationalSecurityException.Revoked";

    /// <summary>Operational security exception expired and visibility was reopened.</summary>
    public const string OperationalSecurityExceptionExpired = "OperationalSecurityException.Expired";

    /// <summary>Remediation instance created from an approved pattern match.</summary>
    public const string RemediationInstanceCreated = "RemediationInstance.Created";

    /// <summary>Scoped operational plan review or denial, without claiming execution.</summary>
    public const string RemediationOperationalPlanReviewDecision = "RemediationInstance.OperationalPlanReviewDecision";

    /// <summary>Remediation instance executed (advisory emit only; no cloud apply).</summary>
    public const string RemediationInstanceExecuted = "RemediationInstance.Executed";

    /// <summary>Remediation instance closed after successful verification.</summary>
    public const string RemediationInstanceClosed = "RemediationInstance.Closed";

    /// <summary>A persisted scoped path verification decision, independent of provider-quality transitions.</summary>
    public const string SecurityEvidencePathVerificationRecorded = "SecurityEvidencePath.VerificationRecorded";

    /// <summary>SecureNow architect neighborhood path recompute after IE-06 diff (SA-13).</summary>
    public const string SecureNowArchitectNeighborhoodRecomputed = "SecureNowArchitect.NeighborhoodRecomputed";

    /// <summary>Operator recorded Proceed / Extend / Stop for a SecureNow architect path.</summary>
    public const string SecureNowPilotPathDispositionRecorded = "SecureNowPilotPath.DispositionRecorded";

    /// <summary>Operator answered a SecureNow inventory/pack question disposition.</summary>
    public const string SecureNowQuestionDispositionAnswered = "SecureNowQuestionDisposition.Answered";

    /// <summary>Operator ignored a SecureNow inventory/pack question disposition.</summary>
    public const string SecureNowQuestionDispositionIgnored = "SecureNowQuestionDisposition.Ignored";

    /// <summary>Operator reopened a SecureNow inventory/pack question disposition.</summary>
    public const string SecureNowQuestionDispositionReopened = "SecureNowQuestionDisposition.Reopened";

    /// <summary>Operator-entered investigation effort inputs for the current scope. Not a customer ROI figure.</summary>
    public const string SecureNowInvestigationEffortInputsRecorded = "SecureNowInvestigationEffort.InputsRecorded";

    /// <summary>Human security asset assertion created (SA-18).</summary>
    public const string SecurityAssetAssertionCreated = "SecurityAssetAssertion.Created";

    /// <summary>Human security asset assertion renewed before expiration (SA-18).</summary>
    public const string SecurityAssetAssertionRenewed = "SecurityAssetAssertion.Renewed";

    /// <summary>Human security asset assertion revoked before expiration (SA-18).</summary>
    public const string SecurityAssetAssertionRevoked = "SecurityAssetAssertion.Revoked";

    /// <summary>Human security asset assertion expired; crown-jewel linkage decays (SA-18).</summary>
    public const string SecurityAssetAssertionExpired = "SecurityAssetAssertion.Expired";

    /// <summary>Human declared resource connection created.</summary>
    public const string SecurityDeclaredConnectionCreated = "SecurityDeclaredConnection.Created";

    /// <summary>Human declared resource connection renewed before expiration.</summary>
    public const string SecurityDeclaredConnectionRenewed = "SecurityDeclaredConnection.Renewed";

    /// <summary>Human declared resource connection revoked before expiration.</summary>
    public const string SecurityDeclaredConnectionRevoked = "SecurityDeclaredConnection.Revoked";

    /// <summary>Human declared resource connection expired.</summary>
    public const string SecurityDeclaredConnectionExpired = "SecurityDeclaredConnection.Expired";

    /// <summary>Operator confirmed an inferred runtime connection proposal.</summary>
    public const string OperatorInferredConnectionConfirmed = "OperatorInferredConnection.Confirmed";

    /// <summary>Operator dismissed an inferred runtime connection proposal.</summary>
    public const string OperatorInferredConnectionDismissed = "OperatorInferredConnection.Dismissed";
}
