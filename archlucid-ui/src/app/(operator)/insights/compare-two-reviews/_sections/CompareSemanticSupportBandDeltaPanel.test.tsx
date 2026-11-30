import { describe, expect, it } from "vitest";

import { CompareSemanticSupportBandDeltaPanel } from "@/app/(operator)/insights/compare-two-reviews/_sections/CompareSemanticSupportBandDeltaPanel";
import { COMPARE_SEMANTIC_SUPPORT_BAND_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-semantic-support-band-nonzero-one-unsealed-not-load-failure-copy";
import { render, screen } from "@testing-library/react";

const sideCounts = {
  supported: 1,
  unchecked: 0,
  unsupported: 0,
  notScored: 0,
  missingStoredBand: 0,
  storedEmptyBand: 0,
  unrecognizedBand: 0,
  decisionGradeTotal: 1,
};

describe("CompareSemanticSupportBandDeltaPanel", () => {
  it("mounts non-zero unsealed honesty beside semantic band counts", () => {
    render(
      <CompareSemanticSupportBandDeltaPanel
        showNonZeroCountsUnsealedHonesty
        view={{
          baseline: { label: "Baseline review", counts: sideCounts, summaryLine: "Supported 1" },
          target: { label: "Updated review", counts: sideCounts, summaryLine: "Supported 1" },
        }}
      />,
    );

    expect(screen.getByTestId("compare-semantic-support-band-nonzero-one-unsealed-not-load-failure")).toHaveTextContent(
      COMPARE_SEMANTIC_SUPPORT_BAND_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE,
    );
  });
});
