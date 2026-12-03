import { describe, expect, it } from "vitest";
import { readEvidenceContradictionReview } from "./evidence-contradiction-review";

describe("scoped evidence review projection", () => {
  const first = { value: "true", source: "capture-a", evidenceReference: "receipt-a", provenance: "ObservedFact" };
  const second = { ...first, value: "false", source: "capture-b", evidenceReference: "receipt-b" };
  const record = (observations: unknown) => ({
    findingType: "EvidenceContradiction", policyRuleId: "unresolved-evidence-contradiction",
    properties: { "evidenceContradiction.review.v1": JSON.stringify({ schemaVersion: 1,
      observations, nextStep: "Compare both receipts." }) },
  });

  it("does not let a generic finding property masquerade as a scoped review", () => {
    expect(readEvidenceContradictionReview({ ...record([first, second]), policyRuleId: "other" })).toBeNull();
  });

  it.each([[first, first], [first, { ...second, evidenceReference: "https://fixture.invalid/" }], [first]])(
    "rejects an unusable or non-competing observation set (%j)", (...rows) => {
      expect(readEvidenceContradictionReview(record(rows))).toBeNull();
    },
  );
});
