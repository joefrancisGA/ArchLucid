import { describe, expect, it } from "vitest";

import {
  selectScopedEvidenceContradictionChecklistRows,
  selectScopedEvidenceContradictionReviews,
} from "./select-scoped-evidence-contradiction-reviews";

describe("selectScopedEvidenceContradictionReviews", () => {
  const review = {
    observations: [
      { value: "true", source: "a", evidenceReference: "receipt-a", provenance: "ObservedFact" },
      { value: "false", source: "b", evidenceReference: "receipt-b", provenance: "ObservedFact" },
    ],
    nextStep: "Compare both receipts.",
  };

  it("returns only checklist rows with a scoped contradiction projection", () => {
    expect(
      selectScopedEvidenceContradictionReviews([
        {
          findingId: "chk-1",
          title: "Hygiene",
          category: null,
          recommendation: null,
          severityValue: null,
        },
        {
          findingId: "chk-2",
          title: "Unresolved evidence conflict",
          category: null,
          recommendation: null,
          severityValue: null,
          contradiction: review,
        },
      ]),
    ).toEqual([{ findingId: "chk-2", review }]);
  });

  it("keeps finding ids on checklist rows for case-link mounts", () => {
    expect(
      selectScopedEvidenceContradictionChecklistRows([
        {
          findingId: "chk-2",
          title: "Unresolved evidence conflict",
          category: null,
          recommendation: null,
          severityValue: null,
          contradiction: review,
        },
      ]),
    ).toEqual([{ findingId: "chk-2", review }]);
  });
});