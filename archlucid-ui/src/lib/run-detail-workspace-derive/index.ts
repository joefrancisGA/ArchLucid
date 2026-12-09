// Barrel: run-detail workspace derivation split by domain.

export type * from "./types";

export { countFindingsBySeverity } from "./finding-metrics";
export { deriveHighestFindingSeverityLabel } from "./finding-metrics";
export { filterUnresolvedFindings } from "./finding-metrics";
export { countOpenFindings } from "./finding-metrics";
export { deriveHighestUnresolvedSeverityLabel } from "./finding-metrics";
export { derivePrimaryConcernFinding } from "./finding-metrics";
export { derivePrimaryConcernLabel } from "./finding-metrics";
export { countFindingsAwaitingAction } from "./finding-metrics";
export { severityLabelForFinding } from "./finding-metrics";
export { deriveArchitectureSystemName } from "./review-metadata";
export {
  resolveRunDetailActionsSystemNameLabel,
  RUN_DETAIL_ACTIONS_SYSTEM_NAME_NOT_STORED,
} from "./review-metadata";
export { deriveSubmittedArchitectureText } from "./review-metadata";
export { deriveHasSubmittedArchitectureDescription } from "./review-metadata";
export { deriveReviewOwnerLabel } from "./review-metadata";
export { deriveReviewTemplateLabel } from "./review-metadata";
export { deriveSignedReviewRecordIdLabel } from "./review-metadata";
export { REVIEW_METADATA_NOT_RECORDED_REASONS } from "./review-metadata";
export { REVIEW_METADATA_NOT_FINALIZED_REASONS } from "./review-metadata";
export { deriveReviewRecordMetadataContext } from "./review-metadata";
export { resolveReviewMetadataAbsentReasons } from "./review-metadata";
export type { ReviewMetadataAbsentReasons, ReviewRecordMetadataContext } from "./review-metadata";
export { deriveLastEvaluatedLabel } from "./review-metadata";
export { deriveFinalizedAtUtc } from "./review-metadata";
export {
  deriveDecisionSnapshotSuppressedReason,
  deriveRunDetailWorkspaceStatus,
  isReviewPipelineIncomplete,
} from "./workspace-status";
export { deriveBlockingApprovalCount } from "./workspace-actions";
export { deriveRecommendedWorkspaceActions } from "./workspace-actions";
export { deriveBlockingFindingHref } from "./workspace-actions";
export { shortenNextActionForPrimaryCta } from "./workspace-actions";
export { normalizeWorkspaceRecommendedActionOwnerOrRole } from "./workspace-actions";
export { formatDecisionSnapshotGovernanceOutcome } from "./decision-snapshot";
export { formatDecisionSnapshotFindingsLine } from "./decision-snapshot";
export {
  reconcileDecisionSnapshotGovernanceOutcome,
  reconcileWorkspaceStatusForStaticDemoShell,
  DECISION_SNAPSHOT_GOVERNANCE_UNAVAILABLE_LINE,
  STATIC_DEMO_WORKSPACE_STATUS_LABEL,
} from "./decision-snapshot-governance-honesty";
export { deriveReviewNextActionLabel } from "./review-presentation";
export { deriveReviewStatusSummary } from "./review-presentation";
export { deriveSponsorBottomLineContent } from "./review-presentation";
export { isProductBrandReviewTitle } from "./review-presentation";
export { deriveReviewHeaderPresentation, deriveWorkingInstrumentReviewHeaderPresentation } from "./review-presentation";
export { derivePackageVersionLabel } from "./review-presentation";
export { deriveEvidenceCoverageSummary } from "./review-presentation";
export { deriveReviewDisplayTitle } from "./review-presentation";
export { deriveOverallPostureLabel } from "./review-presentation";
