import { describe, expect, it } from "vitest";

import { FIRST_REVIEW_SPINE_OPEN_GATE_NOT_STORED } from "@/lib/reviews/first-review-spine-band";
import {
  resolveReviewCognitiveLoadEmptyLine,
  resolveReviewCognitiveLoadNextAction,
  REVIEW_COGNITIVE_LOAD_NEXT_ACTION_FINDINGS_SNAPSHOT_NOT_STORED,
  REVIEW_COGNITIVE_LOAD_NEXT_ACTION_GATE_CLEAR,
} from "@/lib/reviews/review-cognitive-load-copy";

describe("review cognitive load copy", () => {
  it("names evidence before finalize", () => {
    expect(
      resolveReviewCognitiveLoadNextAction({
        openGateReviewTab: "evidence",
        openGateLabel: "Evidence gap",
        evidenceReferenceCountNotStored: false,
      }),
    ).toBe("Complete evidence, then finalize the review record.");
  });

  it("names the sponsor packet when the gate is clear", () => {
    expect(
      resolveReviewCognitiveLoadNextAction({
        openGateReviewTab: null,
        openGateLabel: null,
        evidenceReferenceCountNotStored: false,
      }),
    ).toBe(REVIEW_COGNITIVE_LOAD_NEXT_ACTION_GATE_CLEAR);
    expect(
      resolveReviewCognitiveLoadEmptyLine({
        openGateReviewTab: "review-package",
        evidenceReferenceCountNotStored: false,
      }),
    ).toContain("finalize");
  });

  it("withholds gate-clear language when the findings snapshot was not stored", () => {
    expect(
      resolveReviewCognitiveLoadNextAction({
        openGateReviewTab: null,
        openGateLabel: FIRST_REVIEW_SPINE_OPEN_GATE_NOT_STORED,
        evidenceReferenceCountNotStored: true,
      }),
    ).toBe(REVIEW_COGNITIVE_LOAD_NEXT_ACTION_FINDINGS_SNAPSHOT_NOT_STORED);
    expect(
      resolveReviewCognitiveLoadEmptyLine({
        openGateReviewTab: null,
        openGateLabel: FIRST_REVIEW_SPINE_OPEN_GATE_NOT_STORED,
        evidenceReferenceCountNotStored: true,
      }),
    ).toContain("findings snapshot");
  });
});
