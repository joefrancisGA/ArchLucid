import { describe, expect, it } from "vitest";

import {
  formatDecisionPipelineBuyerLabel,
  formatRecordedDecisionConfidence,
  resolveRecordedDecisionConfidenceNote,
} from "@/lib/decision-explainability-buyer-copy";

describe("decision-explainability-buyer-copy", () => {
  it("maps pipeline slugs to buyer labels", () => {
    expect(formatDecisionPipelineBuyerLabel("authority_rule_v3")).toBe("Authority rules");
    expect(formatDecisionPipelineBuyerLabel("coordinator_v2_merge")).toBe("Coordinator merge");
  });

  it("explains low-confidence accepted decisions", () => {
    expect(
      resolveRecordedDecisionConfidenceNote({
        selectedOption: "Accepted",
        confidence: 0.18,
        buyerConfidenceSource: null,
      }),
    ).toBe("Recorded disposition overrides lower pipeline confidence.");
  });

  it("explains low-confidence non-accept decisions", () => {
    expect(
      resolveRecordedDecisionConfidenceNote({
        selectedOption: "Deferred",
        confidence: 0.18,
        buyerConfidenceSource: null,
      }),
    ).toBe("Recorded disposition overrides lower pipeline confidence.");
  });

  it("labels fraction-encoded confidence", () => {
    expect(formatRecordedDecisionConfidence(0.42)).toBe("42% (recorded as a 0–1 fraction)");
  });

  it("labels omitted decision confidence", () => {
    expect(formatRecordedDecisionConfidence(null)).toBe("Decision confidence was not stored.");
  });

  it("notes when pipeline confidence is missing on a recorded decision (P-10)", () => {
    expect(
      resolveRecordedDecisionConfidenceNote({
        selectedOption: "Accepted",
        confidence: null,
        buyerConfidenceSource: null,
      }),
    ).toBe("Pipeline confidence was not stored on this decision.");
  });

  it("shows the low confidence note below 50 percent but not at 50 percent", () => {
    const recordedDecision = { selectedOption: "Accepted", buyerConfidenceSource: null };

    expect(resolveRecordedDecisionConfidenceNote({ ...recordedDecision, confidence: 0.49 })).toBe(
      "Recorded disposition overrides lower pipeline confidence.",
    );
    expect(resolveRecordedDecisionConfidenceNote({ ...recordedDecision, confidence: 0.5 })).toBeNull();
  });
});
