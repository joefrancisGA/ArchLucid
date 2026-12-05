import { isRecord } from "@/lib/api/api-boundary-normalization";

import type {
  AssessmentCorrectionDisplayState,
  AssessmentCorrectionInvestigationState,
  AssessmentCorrectionStatusView,
  AssessmentCorrectionSupersessionRow,
} from "./assessment-correction-status-types";

const DISPLAY_STATES: readonly AssessmentCorrectionDisplayState[] = [
  "originalSealed",
  "investigationPending",
  "authoritativeCorrected",
  "confirmedInvalid",
  "ambiguous",
  "unverified",
];

const INVESTIGATION_STATES: readonly AssessmentCorrectionInvestigationState[] = [
  "originalSealed",
  "investigationPending",
  "confirmedInvalidity",
  "approvedSuccessor",
];

function readString(record: Record<string, unknown>, ...keys: string[]): string | null {
  for (const key of keys) {
    const value = record[key];

    if (typeof value === "string" && value.trim().length > 0) {
      return value.trim();
    }
  }

  return null;
}

function readNullableGuid(record: Record<string, unknown>, ...keys: string[]): string | null {
  const value = readString(record, ...keys);

  if (value === null) {
    return null;
  }

  // Validate the GUID/UUID format (RFC 4122). Return null for non-GUID strings
  // to avoid misleading callers into thinking the result is always a GUID.
  const guidRegex =
    /^[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i;

  return guidRegex.test(value) ? value : null;
}

function parseDisplayState(raw: string | null): AssessmentCorrectionDisplayState {
  if (raw === null) {
    return "unverified";
  }

  const normalized = raw.charAt(0).toLowerCase() + raw.slice(1);

  if ((DISPLAY_STATES as readonly string[]).includes(normalized)) {
    return normalized as AssessmentCorrectionDisplayState;
  }

  return "unverified";
}

function parseInvestigationState(raw: string | null): AssessmentCorrectionInvestigationState {
  if (raw === null) {
    return "originalSealed";
  }

  const normalized = raw.charAt(0).toLowerCase() + raw.slice(1);

  if ((INVESTIGATION_STATES as readonly string[]).includes(normalized)) {
    return normalized as AssessmentCorrectionInvestigationState;
  }

  return "originalSealed";
}

function parseSupersessionRow(value: unknown): AssessmentCorrectionSupersessionRow | null {
  if (!isRecord(value)) {
    return null;
  }

  const supersessionId = readString(value, "supersessionId", "SupersessionId");
  const originalAssessmentId = readString(value, "originalAssessmentId", "OriginalAssessmentId");
  const correctedAssessmentId = readString(value, "correctedAssessmentId", "CorrectedAssessmentId");
  const originalDescriptorSha256 = readString(value, "originalDescriptorSha256", "OriginalDescriptorSha256");
  const correctedOutputSha256 = readString(value, "correctedOutputSha256", "CorrectedOutputSha256");
  const actorPrincipalId = readString(value, "actorPrincipalId", "ActorPrincipalId");
  const recordedAtUtc = readString(value, "recordedAtUtc", "RecordedAtUtc");

  if (
    supersessionId === null
    || originalAssessmentId === null
    || correctedAssessmentId === null
    || originalDescriptorSha256 === null
    || correctedOutputSha256 === null
    || actorPrincipalId === null
    || recordedAtUtc === null
  ) {
    return null;
  }

  return {
    supersessionId,
    originalAssessmentId,
    correctedAssessmentId,
    originalDescriptorSha256,
    correctedOutputSha256,
    actorPrincipalId,
    investigationState: parseInvestigationState(readString(value, "investigationState", "InvestigationState")),
    recordedAtUtc,
    campaignId: readNullableGuid(value, "campaignId", "CampaignId"),
    supersessionApprovalId: readNullableGuid(value, "supersessionApprovalId", "SupersessionApprovalId"),
  };
}

export function parseAssessmentCorrectionStatusView(value: unknown): AssessmentCorrectionStatusView | null {
  if (!isRecord(value)) {
    return null;
  }

  const originalAssessmentId = readString(value, "originalAssessmentId", "OriginalAssessmentId");

  if (originalAssessmentId === null) {
    return null;
  }

  const historyRaw = value.history ?? value.History;

  // If the server sends `history`/`History` with the wrong shape, treat this as a parse failure
  // rather than silently falling back to an empty history (which can mask API regressions).
  if (historyRaw != null && !Array.isArray(historyRaw)) {
    return null;
  }

  const history = Array.isArray(historyRaw)
    ? historyRaw.map(parseSupersessionRow).filter((row): row is AssessmentCorrectionSupersessionRow => row !== null)
    : [];

  return {
    originalAssessmentId,
    authoritativeAssessmentId: readNullableGuid(value, "authoritativeAssessmentId", "AuthoritativeAssessmentId"),
    state: parseDisplayState(readString(value, "state", "State")),
    history,
  };
}