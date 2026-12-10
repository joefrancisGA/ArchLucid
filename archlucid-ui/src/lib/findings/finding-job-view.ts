import type { GovernanceFindingQueueRow } from "@/app/(operator)/governance/findings/governance-finding-queue-row";
import type { FindingDispositionKind } from "@/lib/api/governance-stickiness-api";
import {
  isGovernanceRowSponsorPacketTrustEligible,
  isReviewFindingSponsorPacketTrustEligible,
} from "@/lib/findings/finding-trust-triage";
import {
  isCannotDetermineReviewFinding,
  isContradictionReviewFinding,
  isCoverageGapReviewFinding,
  isFindingMergeConflictReviewFinding,
  isUnresolvedAuthorityConflictFinding,
  isVerifyHypothesisReviewFinding,
} from "@/lib/review-quality/finding-quality-signals";
import {
  prioritizeVerifyHypothesisInvestigationFindings,
  readVerifyHypothesisInvestigationReview,
  VERIFY_HYPOTHESIS_INVESTIGATION_REVIEW_PROPERTY,
} from "@/lib/findings/verify-hypothesis-investigation-review";

export {
  prioritizeVerifyHypothesisInvestigationFindings,
  readVerifyHypothesisInvestigationReview,
  VERIFY_HYPOTHESIS_INVESTIGATION_REVIEW_PROPERTY,
};
import {
  coerceArchitectureFindingSeverity,
  humanReviewStatusDisplay,
  type QuickDecisionFinding,
} from "@/lib/quick-decision-summary-derive";

export type FindingJobView =
  | "needs-my-decision"
  | "needs-governance"
  | "ready-for-sponsor-packet"
  | "deferred"
  | "answer-these-questions"
  | "verify-hypotheses"
  | "resolve-contradictions"
  | "coverage-gaps"
  | "disposition-closed";

export const DEFAULT_FINDING_JOB_VIEW: FindingJobView = "needs-my-decision";

export const FINDING_JOB_VIEW_LABELS: Record<FindingJobView, string> = {
  "needs-my-decision": "Needs my decision",
  "needs-governance": "Needs governance",
  "ready-for-sponsor-packet": "Ready for sponsor packet",
  deferred: "Deferred",
  "answer-these-questions": "Answer these questions",
  "verify-hypotheses": "Verify hypotheses",
  "resolve-contradictions": "Resolve contradictions",
  "coverage-gaps": "Coverage gaps",
  "disposition-closed": "Disposition closed",
};

/**
 * Job-view assignment priority (first match wins) — documented SoT for TB-2179.
 * A finding appears in exactly one primary job view at a time.
 */
export const FINDING_JOB_VIEW_ASSIGNMENT_ORDER: readonly FindingJobView[] = [
  "deferred",
  "resolve-contradictions",
  "answer-these-questions",
  "verify-hypotheses",
  "coverage-gaps",
  "ready-for-sponsor-packet",
  "needs-governance",
  "needs-my-decision",
];

const READY_DISPOSITIONS: readonly FindingDispositionKind[] = [
  "Accepted",
  "RejectedAsNotApplicable",
  "Remediated",
];

function normalizeDisposition(value: string | null | undefined): string {
  return (value ?? "").trim();
}

function readDispositionFromReviewFinding(finding: QuickDecisionFinding): string | null {
  try {
    const parsed: unknown = JSON.parse(finding.aiReasoning.wireJson);

    if (parsed === null || typeof parsed !== "object" || Array.isArray(parsed)) {
      return null;
    }

    const disposition = (parsed as { latestDisposition?: unknown }).latestDisposition;

    return typeof disposition === "string" && disposition.trim().length > 0 ? disposition.trim() : null;
  } catch {
    return null;
  }
}

function isReadyDisposition(disposition: string): boolean {
  return READY_DISPOSITIONS.some((entry) => entry === disposition);
}

function isGovernanceOpenRow(row: GovernanceFindingQueueRow): boolean {
  if (row.recordKind !== "finding") {
    return false;
  }

  const normalized = row.status.toLowerCase();

  if (normalized.includes("recorded") || normalized.includes("closed") || normalized.includes("resolved")) {
    return false;
  }

  return true;
}

/** True when the finding records an affirmative approved decision for apply-change override checks (TB-2311). */
export function isApprovedDecisionFinding(finding: QuickDecisionFinding): boolean {
  const reviewStatus = humanReviewStatusDisplay(finding.humanReviewStatus);

  if (reviewStatus?.label === "Approved" || reviewStatus?.label === "Overridden") {
    return true;
  }

  const disposition = normalizeDisposition(readDispositionFromReviewFinding(finding));

  return disposition === "Accepted";
}

/** True when human review or disposition closes the finding for approval gating. */
export function isReviewFindingDispositionClosed(finding: QuickDecisionFinding): boolean {
  const reviewStatus = humanReviewStatusDisplay(finding.humanReviewStatus);

  if (reviewStatus?.label === "Approved" || reviewStatus?.label === "Overridden") {
    return true;
  }

  const disposition = normalizeDisposition(readDispositionFromReviewFinding(finding));

  return isReadyDisposition(disposition);
}

function isHumanReviewClosed(reviewStatus: ReturnType<typeof humanReviewStatusDisplay>): boolean {
  return reviewStatus?.label === "Approved" || reviewStatus?.label === "Overridden";
}

export function classifyReviewFindingJobView(finding: QuickDecisionFinding): FindingJobView {
  if (isUnresolvedAuthorityConflictFinding(finding)) {
    return "resolve-contradictions";
  }

  const disposition = normalizeDisposition(readDispositionFromReviewFinding(finding));
  const reviewStatus = humanReviewStatusDisplay(finding.humanReviewStatus);

  if (disposition === "Deferred") {
    return "deferred";
  }

  if (isReadyDisposition(disposition) || isHumanReviewClosed(reviewStatus)) {
    if (isReviewFindingSponsorPacketTrustEligible(finding)) {
      return "ready-for-sponsor-packet";
    }

    if (isHumanReviewClosed(reviewStatus)) {
      return "needs-my-decision";
    }

    return "disposition-closed";
  }

  if (isContradictionReviewFinding(finding)) {
    return "resolve-contradictions";
  }

  if (isFindingMergeConflictReviewFinding(finding)) {
    return "resolve-contradictions";
  }

  if (isCannotDetermineReviewFinding(finding)) {
    return "answer-these-questions";
  }

  if (isVerifyHypothesisReviewFinding(finding)) {
    return "verify-hypotheses";
  }

  if (isCoverageGapReviewFinding(finding)) {
    return "coverage-gaps";
  }

  if (isReviewFindingSponsorPacketTrustEligible(finding)) {
    return "ready-for-sponsor-packet";
  }

  if (
    disposition === "NeedsEvidence"
    || reviewStatus?.label === "Rejected"
  ) {
    return "needs-governance";
  }

  return "needs-my-decision";
}

function mapGovernanceRowForJobViewClassification(row: GovernanceFindingQueueRow): QuickDecisionFinding {
  return {
    findingId: row.findingId,
    title: row.title,
    recommendation: row.recommended,
    severityValue: coerceArchitectureFindingSeverity(row.severity),
    findingOrder: 0,
    aiReasoning: { wireJson: "{}", reasoningTrace: "" },
    isMuted: false,
    muteReason: null,
    policyRuleId: row.policyRuleId,
    evidenceRefCount: row.evidenceRefCount,
    confidenceLevel: row.traceConfidenceLevel ?? null,
    humanReviewStatus: null,
    trustLabel: null,
    // The queue row carries no tier and lane classification does not read one. Deriving it from the
    // policy rule keeps this synthetic finding honest if a future lane rule starts consulting it.
    enforcementTier: (row.policyRuleId ?? "").length > 0 ? "PolicyViolation" : "Advisory",
  };
}

export function classifyGovernanceFindingJobView(row: GovernanceFindingQueueRow): FindingJobView {
  if (row.recordKind !== "finding") {
    return "needs-my-decision";
  }

  const disposition = normalizeDisposition(row.latestDisposition);
  const humanReview = (row.humanReviewStatusLabel ?? "").toLowerCase();

  if (disposition === "Deferred") {
    return "deferred";
  }

  if (isReadyDisposition(disposition) || humanReview.includes("approved") || humanReview.includes("overridden")) {
    if (isGovernanceRowSponsorPacketTrustEligible(row)) {
      return "ready-for-sponsor-packet";
    }

    if (humanReview.includes("approved") || humanReview.includes("overridden")) {
      return "needs-my-decision";
    }

    return "disposition-closed";
  }

  const mappedRow = mapGovernanceRowForJobViewClassification(row);

  if (isContradictionReviewFinding(mappedRow)) {
    return "resolve-contradictions";
  }

  if (isFindingMergeConflictReviewFinding(mappedRow)) {
    return "resolve-contradictions";
  }

  if (isCannotDetermineReviewFinding(mappedRow)) {
    return "answer-these-questions";
  }

  if (isVerifyHypothesisReviewFinding(mappedRow)) {
    return "verify-hypotheses";
  }

  if (isCoverageGapReviewFinding(mappedRow)) {
    return "coverage-gaps";
  }

  if (
    disposition === "NeedsEvidence"
    || humanReview.includes("rejected")
    || (isGovernanceOpenRow(row) && disposition.length === 0 && row.severity.toLowerCase() !== "info")
  ) {
    return "needs-governance";
  }

  if (humanReview.includes("pending") || disposition.length === 0) {
    return "needs-my-decision";
  }

  return "needs-my-decision";
}

export function matchesReviewFindingJobView(
  finding: QuickDecisionFinding,
  jobView: FindingJobView,
): boolean {
  return classifyReviewFindingJobView(finding) === jobView;
}

export function matchesGovernanceFindingJobView(
  row: GovernanceFindingQueueRow,
  jobView: FindingJobView,
): boolean {
  return classifyGovernanceFindingJobView(row) === jobView;
}

export function countReviewFindingsForJobView(
  findings: readonly QuickDecisionFinding[],
  jobView: FindingJobView,
): number {
  return findings.filter((finding) => (!finding.isMuted || (jobView === "resolve-contradictions" && isUnresolvedAuthorityConflictFinding(finding)))
    && matchesReviewFindingJobView(finding, jobView)).length;
}

export function countGovernanceRowsForJobView(
  rows: readonly GovernanceFindingQueueRow[],
  jobView: FindingJobView,
): number {
  return rows.filter((row) => matchesGovernanceFindingJobView(row, jobView)).length;
}

export function filterReviewFindingsForJobView(
  findings: readonly QuickDecisionFinding[],
  jobView: FindingJobView,
): QuickDecisionFinding[] {
  return findings.filter((finding) => (!finding.isMuted || (jobView === "resolve-contradictions" && isUnresolvedAuthorityConflictFinding(finding)))
    && matchesReviewFindingJobView(finding, jobView));
}

/** TB-2414 / verify-hypotheses lane: investigation-eligible rows first; does not re-score severity or confidence. */
export function applyVerifyHypothesesJobViewSort(
  findings: readonly QuickDecisionFinding[],
  jobView: FindingJobView,
): QuickDecisionFinding[] {
  if (jobView !== "verify-hypotheses") {
    return [...findings];
  }

  return prioritizeVerifyHypothesisInvestigationFindings(findings);
}

export function filterGovernanceRowsForJobView(
  rows: readonly GovernanceFindingQueueRow[],
  jobView: FindingJobView,
): GovernanceFindingQueueRow[] {
  return rows.filter((row) => matchesGovernanceFindingJobView(row, jobView));
}

/** Returns null when the job-view filter bar is hidden so callers skip row filtering (GOF P0-4). */
export function resolveEffectiveFindingJobView(
  jobView: FindingJobView,
  filterBarVisible: boolean,
): FindingJobView | null {
  if (filterBarVisible) {
    return jobView;
  }

  return null;
}
