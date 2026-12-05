import type { ApiLoadFailureState } from "@/lib/api-load-failure";

const careerBlockType = "https://archlucid.example.org/errors#career-artifact-blocked";

/** Only the server's Career 409 is shared by export history and the ZIP download. */
export function runZipCareerBlockedReason(failure: ApiLoadFailureState | null): string | null {
  if (failure?.httpStatus !== 409
    || (failure.problem?.type !== careerBlockType && failure.problem?.errorCode !== "CAREER_ARTIFACT_BLOCKED")) {
    return null;
  }
  return failure.problem.detail?.trim() || "Career export is blocked for this review.";
}

function record(value: unknown): Record<string, unknown> | null {
  return value !== null && typeof value === "object" && !Array.isArray(value)
    ? value as Record<string, unknown>
    : null;
}

function engineTypes(list: unknown): string[] {
  if (!Array.isArray(list)) return [];
  const names = new Map<string, string>();
  for (const entry of list) {
    const type = record(entry)?.engineType;
    if (typeof type === "string" && type.trim()) {
      const name = type.trim();
      names.set(name.toLowerCase(), name);
    }
  }
  return [...names.values()].sort((left, right) => left.localeCompare(right));
}

/** This is evidence of stored findings and failures, not a reconstruction of engine execution. */
export function readZipFindingEngineEvidence(snapshot: unknown) {
  const value = record(snapshot);
  return {
    withFindings: engineTypes(value?.findings),
    withFailures: engineTypes(value?.engineFailures),
  };
}
