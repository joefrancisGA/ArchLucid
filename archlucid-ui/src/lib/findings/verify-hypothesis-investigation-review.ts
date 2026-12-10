import type { QuickDecisionFinding } from "@/lib/quick-decision-summary-derive";

/** Run-detail finding `properties` payload — populated server-side from SecureNow criticality + evidence-gap signals. */
export const VERIFY_HYPOTHESIS_INVESTIGATION_REVIEW_PROPERTY = "securenow.verifyHypothesisInvestigation.review.v1";

const BUSINESS_CRITICALITY_NOT_STORED = "business criticality was not stored.";

export type VerifyHypothesisInvestigationReview = {
  readonly nextAction: string;
};

function readWireProperties(wireJson: string): Record<string, unknown> | null {
  try {
    const parsed: unknown = JSON.parse(wireJson);

    if (parsed === null || typeof parsed !== "object" || Array.isArray(parsed)) {
      return null;
    }

    const record = parsed as {
      properties?: Record<string, unknown>;
      Properties?: Record<string, unknown>;
    };
    const properties = record.properties ?? record.Properties;

    if (properties === null || properties === undefined || typeof properties !== "object" || Array.isArray(properties)) {
      return null;
    }

    return properties;
  } catch {
    return null;
  }
}

function isNonEmptyBoundedText(value: unknown, maxLength: number): value is string {
  return typeof value === "string" && value.trim().length > 0 && value.length <= maxLength
    && !/[\u0000-\u001f\u007f-\u009f]/u.test(value);
}

function isRecordedBusinessCriticality(value: unknown): value is string {
  if (!isNonEmptyBoundedText(value, 64)) {
    return false;
  }

  const normalized = value.trim().toLowerCase();

  if (normalized === BUSINESS_CRITICALITY_NOT_STORED) {
    return false;
  }

  return normalized.includes("not stored") === false;
}

/** Returns investigation next action when the wire records a public-path-to-critical scenario and a specific evidence gap. */
export function readVerifyHypothesisInvestigationReview(
  finding: QuickDecisionFinding,
): VerifyHypothesisInvestigationReview | null {
  const properties = readWireProperties(finding.aiReasoning.wireJson);

  if (properties === null) {
    return null;
  }

  const raw = properties[VERIFY_HYPOTHESIS_INVESTIGATION_REVIEW_PROPERTY];

  if (typeof raw !== "string" || raw.length > 21_000) {
    return null;
  }

  try {
    const row: unknown = JSON.parse(raw);

    if (typeof row !== "object" || row === null) {
      return null;
    }

    const candidate = row as Record<string, unknown>;

    if (candidate.schemaVersion !== 1) {
      return null;
    }

    if (candidate.publicPathToBusinessCriticalAsset !== true) {
      return null;
    }

    if (!isRecordedBusinessCriticality(candidate.businessCriticality)) {
      return null;
    }

    const nextAction = candidate.nextAction;

    if (!isNonEmptyBoundedText(nextAction, 300)) {
      return null;
    }

    return { nextAction: nextAction.trim() };
  } catch {
    return null;
  }
}

/** Verify-hypotheses job view only: eligible rows first without changing severity, confidence, or row fields. */
export function prioritizeVerifyHypothesisInvestigationFindings(
  findings: readonly QuickDecisionFinding[],
): QuickDecisionFinding[] {
  const eligible: QuickDecisionFinding[] = [];
  const ordinary: QuickDecisionFinding[] = [];

  for (const finding of findings) {
    if (readVerifyHypothesisInvestigationReview(finding) !== null) {
      eligible.push(finding);
    } else {
      ordinary.push(finding);
    }
  }

  return [...eligible, ...ordinary];
}