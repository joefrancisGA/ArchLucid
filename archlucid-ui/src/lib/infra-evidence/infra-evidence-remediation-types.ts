/** UI types for IE-UX-05 remediation factory workbench. */

import type { AttackerSecurityStatePathAuthority } from "@/lib/security-evidence-path-types";

export type RemediationInstanceStatus =
  | "Classified"
  | "PreflightPassed"
  | "PreflightBlocked"
  | "Approved"
  | "WaveAssigned"
  | "Executed"
  | "ChangeImplemented"
  | "Verified"
  | "VerificationFailed"
  | "Closed";

export type RemediationWorkbenchColumn =
  | "draft"
  | "preflight"
  | "approved"
  | "executed"
  | "implemented"
  | "verified"
  | "verification-failed"
  | "closed";

export type RemediationInstanceSummary = {
  instanceId: string;
  findingId: string;
  patternKey: string;
  status: RemediationInstanceStatus;
  automationLevel: string;
  cloudResourceId: string | null;
  waveId: string | null;
  preflightSnapshotId: string | null;
  executionSnapshotId: string | null;
  verificationSnapshotId: string | null;
  createdUtc: string;
  updatedUtc: string;
};

export type RemediationInstanceEvidenceSummary = {
  evidenceId: string;
  phase: string;
  payloadJson: string;
  createdUtc: string;
};

export type RemediationPatternMatchSummary = {
  matchResultId: string;
  patternKey: string;
  patternVersion: string;
  matchKind: string;
  explainText: string;
};

export type OperationalSecurityFindingSummary = {
  findingId: string;
  title: string;
  severity: string | null;
  status: string | null;
  cloudResourceId: string | null;
  controlId: string | null;
};

export type VerifiedRemediationAssociationIdentifier = {
  associationId: string;
  instanceId: string;
  verificationSnapshotId: string;
  controlId: string;
  assessmentId: string | null;
  createdUtc: string;
  updatedUtc: string;
};

export type RemediationInstanceDetail = {
  instance: RemediationInstanceSummary;
  finding: OperationalSecurityFindingSummary | null;
  activeMatch: RemediationPatternMatchSummary | null;
  evidence: RemediationInstanceEvidenceSummary[];
  verifiedRemediationAssociations: VerifiedRemediationAssociationIdentifier[];
  timingAdvisory?: {
    recommendation: string;
    window: string;
    rollback: string;
    timingAndRollbackReady: boolean;
  } | null;
};

export type RemediationInstanceOperationResult = {
  succeeded: boolean;
  instanceId: string | null;
  status: RemediationInstanceStatus | null;
  blockers: string[];
  errorMessage: string | null;
};

export type RemediationWaveProgressSummary = {
  waveId: string;
  name: string;
  status: string;
  memberCount: number;
  targetSize: number | null;
};

export type RemediationPortfolioAdvisory = {
  status: string;
  stagedAlternative: {
    rolloutId: string;
    stageIds: string[];
    actionCount: number;
    worstCaseServiceSeconds: number;
  } | null;
  evidenceGaps: string[];
};

export type RemediationSecondOrderPlanningAdvisory = {
  verdict: string;
  blocksApproval: boolean;
  reasons: string[];
};

export type RemediationFactoryWorkbenchSummary = {
  factoryMetrics: {
    openFindings: number;
    /** Null when the factory summary omitted the field. Zero is a real count. */
    criticalExposureCount: number | null;
    remediatedThisWeek: number;
    verificationFailureCount: number;
    businessBlockedCount: number;
  };
  openInstancesByStatus: Record<string, number>;
  waves: RemediationWaveProgressSummary[];
  portfolioAdvisory?: RemediationPortfolioAdvisory | null;
  secondOrderPlanningAdvisory?: RemediationSecondOrderPlanningAdvisory | null;
};

export type RemediationPrioritizedFinding = {
  findingId: string;
  totalScore: number;
  explanationSummary: string;
  cloudResourceId: string | null;
  controlId: string | null;
  patternKey: string | null;
  stateAwarePathAuthority: AttackerSecurityStatePathAuthority | null;
};

export const REMEDIATION_EXECUTE_DISCLAIMER =
  "Execute emits advisory Terraform artifacts only. Nothing is applied to Azure or ARM." as const;

export const REMEDIATION_WORKBENCH_COLUMNS: readonly {
  readonly id: RemediationWorkbenchColumn;
  readonly label: string;
}[] = [
  { id: "draft", label: "Draft" },
  { id: "preflight", label: "Preflight" },
  { id: "approved", label: "Approved" },
  { id: "executed", label: "Advisory generated" },
  { id: "implemented", label: "Change implemented" },
  { id: "verified", label: "Change verified" },
  { id: "verification-failed", label: "Verification failed" },
  { id: "closed", label: "Closed" },
];

const REMEDIATION_INSTANCE_STATUS_VALUES: ReadonlySet<RemediationInstanceStatus> = new Set([
  "Classified",
  "PreflightPassed",
  "PreflightBlocked",
  "Approved",
  "WaveAssigned",
  "Executed",
  "ChangeImplemented",
  "Verified",
  "VerificationFailed",
  "Closed",
]);

export function parseRemediationInstanceStatusFilter(value: string): RemediationInstanceStatus | null {
  const trimmed = value.trim();

  if (!REMEDIATION_INSTANCE_STATUS_VALUES.has(trimmed as RemediationInstanceStatus)) {
    return null;
  }

  return trimmed as RemediationInstanceStatus;
}

export function remediationInstanceStatusLabel(status: RemediationInstanceStatus): string {
  switch (status) {
    case "Executed":
      return "Advisory generated";
    case "ChangeImplemented":
      return "Change implemented";
    case "Verified":
      return "Change verified";
    case "VerificationFailed":
      return "Verification failed";
    default:
      return status;
  }
}
