import { describe, expect, it } from "vitest";

import { CompareClassificationBandDeltaPanel } from "@/app/(operator)/insights/compare-two-reviews/_sections/CompareClassificationBandDeltaPanel";
import { COMPARE_CLASSIFICATION_BAND_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-classification-band-nonzero-one-unsealed-not-load-failure-copy";
import { render, screen } from "@testing-library/react";

const counts = { decisionGrade: 1, checklist: 0, uncited: 0, unclassified: 0 };

describe("CompareClassificationBandDeltaPanel", () => {
  it("mounts non-zero unsealed honesty beside classification counts", () => {
    render(
      <CompareClassificationBandDeltaPanel
        showNonZeroCountsUnsealedHonesty
        view={{
          baseline: { label: "Baseline review", counts, summaryLine: "Decision-grade: 1" },
          target: { label: "Updated review", counts, summaryLine: "Decision-grade: 1" },
        }}
      />,
    );

    expect(screen.getByTestId("compare-classification-band-nonzero-one-unsealed-not-load-failure")).toHaveTextContent(
      COMPARE_CLASSIFICATION_BAND_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE,
    );
  });
});
