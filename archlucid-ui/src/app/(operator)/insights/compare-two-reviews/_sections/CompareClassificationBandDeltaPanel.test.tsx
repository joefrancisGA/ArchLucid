import { describe, expect, it } from "vitest";

import { CompareClassificationBandDeltaPanel } from "@/app/(operator)/insights/compare-two-reviews/_sections/CompareClassificationBandDeltaPanel";
import { COMPARE_CLASSIFICATION_BAND_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-classification-band-nonzero-one-unsealed-not-load-failure-copy";
import { render, screen, within } from "@testing-library/react";

const counts = { decisionGrade: 1, checklist: 0, uncited: 0, unclassified: 0 };

describe("CompareClassificationBandDeltaPanel", () => {
  it("mounts non-zero unsealed honesty beside classification counts", () => {
    render(
      <CompareClassificationBandDeltaPanel
        showNonZeroCountsUnsealedHonesty
        view={{
          baseline: { label: "Baseline review", counts, summaryLine: "Decision-grade: 1" },
          target: {
            label: "Updated review",
            counts: { ...counts, decisionGrade: 3 },
            summaryLine: "Decision-grade: 3",
          },
        }}
      />,
    );

    expect(screen.getByTestId("compare-classification-band-nonzero-one-unsealed-not-load-failure")).toHaveTextContent(
      COMPARE_CLASSIFICATION_BAND_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE,
    );
    const baseline = screen.getByTestId("compare-classification-band-baseline-review");
    const updated = screen.getByTestId("compare-classification-band-updated-review");
    expect(within(baseline).getByRole("definition")).toHaveTextContent(/^Decision-grade: 1$/);
    expect(within(updated).getByRole("definition")).toHaveTextContent(/^Decision-grade: 3$/);
  });
});
