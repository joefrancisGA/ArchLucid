/** Names the single prerequisite blocking a deliverable export — not a failed download. */
export const RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_CAPTURE_LINE =
  "This export is blocked because inventory capture is still incomplete — not because the download failed." as const;

export const RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_SEAL_LINE =
  "This export is blocked because the review is not sealed yet — not because the download failed." as const;

export const RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_FINALIZE_LINE =
  "This export is blocked because evidence is not finalized yet — not because the download failed." as const;

export type DeliverablesBlockedPrerequisiteKind = "capture" | "seal" | "finalize";

export function resolveDeliverablesBlockedPrerequisiteKind(input: {
  readonly captureIncomplete: boolean;
  readonly packageSealed: boolean;
}): DeliverablesBlockedPrerequisiteKind {
  if (input.captureIncomplete) {
    return "capture";
  }

  if (!input.packageSealed) {
    return "seal";
  }

  return "finalize";
}

export function deliverablesBlockedPrerequisiteLine(kind: DeliverablesBlockedPrerequisiteKind): string {
  if (kind === "capture") {
    return RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_CAPTURE_LINE;
  }

  if (kind === "seal") {
    return RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_SEAL_LINE;
  }

  return RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_FINALIZE_LINE;
}
