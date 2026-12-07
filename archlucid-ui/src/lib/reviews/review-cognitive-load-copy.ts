import type { ReviewDetailTabId } from "@/lib/review-detail-workspace-tabs";
import { FIRST_REVIEW_SPINE_OPEN_GATE_NOT_STORED } from "@/lib/reviews/first-review-spine-band";

/** One sentence for the nouns a first session asks about. Not a second help rail. */
export const REVIEW_COGNITIVE_LOAD_GLOSSARY_LINE =
  "Evidence supports findings. Review provenance shows linkage for one run — not a full audit export. Finalize locks the review record. The sponsor packet is what you send." as const;

export const REVIEW_COGNITIVE_LOAD_NEXT_ACTION_EVIDENCE =
  "Complete evidence, then finalize the review record." as const;

export const REVIEW_COGNITIVE_LOAD_NEXT_ACTION_FINALIZE =
  "Finalize the review record, then open the sponsor packet to share it." as const;

export const REVIEW_COGNITIVE_LOAD_NEXT_ACTION_SPONSOR =
  "Open the sponsor packet. This review record is ready to send." as const;

/** First-review spine when no open gate is stored and evidence counts are present. */
export const REVIEW_COGNITIVE_LOAD_NEXT_ACTION_GATE_CLEAR =
  "Open the sponsor packet and download the briefing when ready to send." as const;

export const REVIEW_COGNITIVE_LOAD_NEXT_ACTION_FINDINGS_SNAPSHOT_NOT_STORED =
  "Findings snapshot was not stored — refresh this review after the assessment finishes before you treat the gate as clear." as const;

export const REVIEW_COGNITIVE_LOAD_NEXT_ACTION_CONTINUE =
  "Do the next action named below. The tabs stay for navigation." as const;

export const REVIEW_COGNITIVE_LOAD_EMPTY_EVIDENCE_LINE =
  "Evidence is empty until a capture is stored. Open the Evidence tab after collection finishes." as const;

export const REVIEW_COGNITIVE_LOAD_EMPTY_EXPORT_LINE =
  "The sponsor packet stays closed until you finalize. Open the Sponsor packet tab to finish the review record." as const;

export const REVIEW_COGNITIVE_LOAD_EMPTY_FINDINGS_SNAPSHOT_LINE =
  "Classification counts and open-gate links stay hidden until a findings snapshot is stored." as const;

export const REVIEW_COGNITIVE_LOAD_SPONSOR_PRIMARY_LABEL = "Open sponsor packet" as const;

export function resolveReviewCognitiveLoadNextAction(input: {
  readonly openGateReviewTab: ReviewDetailTabId | null;
  readonly openGateLabel: string | null;
  readonly evidenceReferenceCountNotStored: boolean;
}): string {
  if (input.openGateLabel === FIRST_REVIEW_SPINE_OPEN_GATE_NOT_STORED) {
    return REVIEW_COGNITIVE_LOAD_NEXT_ACTION_FINDINGS_SNAPSHOT_NOT_STORED;
  }

  if (input.evidenceReferenceCountNotStored || input.openGateReviewTab === "evidence") {
    return REVIEW_COGNITIVE_LOAD_NEXT_ACTION_EVIDENCE;
  }

  if (input.openGateReviewTab === "review-package") {
    return REVIEW_COGNITIVE_LOAD_NEXT_ACTION_FINALIZE;
  }

  if (input.openGateLabel === null) {
    return REVIEW_COGNITIVE_LOAD_NEXT_ACTION_GATE_CLEAR;
  }

  return REVIEW_COGNITIVE_LOAD_NEXT_ACTION_CONTINUE;
}

export function resolveReviewCognitiveLoadEmptyLine(input: {
  readonly openGateReviewTab: ReviewDetailTabId | null;
  readonly evidenceReferenceCountNotStored: boolean;
  readonly openGateLabel?: string | null;
}): string | null {
  if (input.openGateLabel === FIRST_REVIEW_SPINE_OPEN_GATE_NOT_STORED) {
    return REVIEW_COGNITIVE_LOAD_EMPTY_FINDINGS_SNAPSHOT_LINE;
  }

  if (input.evidenceReferenceCountNotStored || input.openGateReviewTab === "evidence") {
    return REVIEW_COGNITIVE_LOAD_EMPTY_EVIDENCE_LINE;
  }

  if (input.openGateReviewTab === "review-package") {
    return REVIEW_COGNITIVE_LOAD_EMPTY_EXPORT_LINE;
  }

  return null;
}
export const REVIEW_COGNITIVE_LOAD_EVIDENCE_PRIMARY_LABEL = "Open evidence" as const;

export const REVIEW_COGNITIVE_LOAD_FINALIZE_PRIMARY_LABEL = "Open sponsor packet" as const;

export type ReviewCognitiveLoadPrimaryAction = {
  readonly label: string;
  readonly href: string;
};

export function resolveReviewCognitiveLoadPrimaryAction(input: {
  readonly openGateReviewTab: ReviewDetailTabId | null;
  readonly openGateLabel: string | null;
  readonly evidenceReferenceCountNotStored: boolean;
  readonly openGateHref: string | null;
  readonly sponsorPacketHref: string | null;
}): ReviewCognitiveLoadPrimaryAction | null {
  if (input.openGateHref !== null && input.openGateLabel !== null && input.openGateReviewTab !== null) {
    const trimmed = input.openGateLabel.trim();

    if (trimmed.length > 0) {
      return { label: `Open gate: ${trimmed}`, href: input.openGateHref };
    }

    return { label: "Open the gate", href: input.openGateHref };
  }

  if (input.evidenceReferenceCountNotStored || input.openGateReviewTab === "evidence") {
    if (input.openGateHref !== null) {
      return { label: REVIEW_COGNITIVE_LOAD_EVIDENCE_PRIMARY_LABEL, href: input.openGateHref };
    }

    return null;
  }

  if (input.openGateReviewTab === "review-package" && input.sponsorPacketHref !== null) {
    return { label: REVIEW_COGNITIVE_LOAD_FINALIZE_PRIMARY_LABEL, href: input.sponsorPacketHref };
  }

  if (input.openGateLabel === null && input.sponsorPacketHref !== null) {
    return { label: REVIEW_COGNITIVE_LOAD_SPONSOR_PRIMARY_LABEL, href: input.sponsorPacketHref };
  }

  return null;
}