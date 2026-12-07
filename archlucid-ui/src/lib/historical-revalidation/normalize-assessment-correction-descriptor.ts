import { isAssessmentCorrectionDescriptorSha256 } from "./assessment-correction-status-api";

/** Canonical 64-char lowercase SHA-256 for assessment-correction status pins (FND-110). */
export function normalizeAssessmentCorrectionDescriptorSha256(
  raw: string | null | undefined,
): string | null {
  if (raw === null || raw === undefined) {
    return null;
  }

  let value = raw.trim().toLowerCase();

  if (value.startsWith("sha256:")) {
    value = value.slice("sha256:".length).trim();
  }

  if (!isAssessmentCorrectionDescriptorSha256(value)) {
    return null;
  }

  return value;
}