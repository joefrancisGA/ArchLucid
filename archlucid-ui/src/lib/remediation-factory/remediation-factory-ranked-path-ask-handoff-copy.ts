export const REMEDIATION_FACTORY_RANKED_PATH_ASK_HANDOFF_LABEL = "Ask about this stored path" as const;

export type RemediationFactoryRankedPathAskHandoffDisabledInput = {
  readonly securityEvidencePathId: string | null | undefined;
  readonly snapshotId: string | null | undefined;
  readonly disabled?: boolean;
};

export function formatRemediationFactoryRankedPathAskHandoffDisabledLine(
  input: RemediationFactoryRankedPathAskHandoffDisabledInput,
): string {
  const pathId = input.securityEvidencePathId?.trim() ?? "";
  const snapshotId = input.snapshotId?.trim() ?? "";

  if (pathId.length === 0) {
    return "Select a ranked path before Ask can ground on stored path evidence.";
  }

  if (snapshotId.length === 0) {
    return "This ranked path has no capture snapshot, so Ask cannot ground on stored path evidence.";
  }

  // Callers set disabled only when the newest snapshot capture status is Partial.
  return "Ask stays off for this path while the latest capture is partial. Selecting the path again does not ground Ask.";
}
