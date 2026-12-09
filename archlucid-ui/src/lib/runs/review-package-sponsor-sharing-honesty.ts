import type { DecisionSnapshotProofGateLoadState } from "@/lib/run-detail-workspace-derive/decision-snapshot-governance-honesty";

export const REVIEW_PACKAGE_SHARING_PROOF_UNAVAILABLE_COPY =
  "Sponsor proof gate did not load — treat sharing readiness as unknown." as const;

export const REVIEW_PACKAGE_SHARING_PROOF_VERIFYING_COPY =
  "Verifying sponsor proof gate before confirming sharing readiness…" as const;

export function resolveReviewPackageSharingLine(input: {
  readonly commitBlockedReason: string | null | undefined;
  readonly proofGateLoadState: DecisionSnapshotProofGateLoadState;
}): string {
  if (input.commitBlockedReason === undefined) {
    return "Share block status was not stored.";
  }

  const blocked = (input.commitBlockedReason ?? "").trim();

  if (blocked.length > 0) {
    return blocked;
  }

  if (input.proofGateLoadState === "pending") {
    return REVIEW_PACKAGE_SHARING_PROOF_VERIFYING_COPY;
  }

  if (input.proofGateLoadState === "unavailable") {
    return REVIEW_PACKAGE_SHARING_PROOF_UNAVAILABLE_COPY;
  }

  return "Nothing on this package blocks sharing.";
}