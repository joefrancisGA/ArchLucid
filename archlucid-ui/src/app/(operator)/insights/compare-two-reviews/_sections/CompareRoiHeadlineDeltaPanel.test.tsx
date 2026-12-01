import { describe, expect, it } from "vitest";

import { COMPARE_ROI_NO_ESTIMATED_SAVINGS_LABEL } from "@/lib/review-quality/compare-roi-headline-delta";
import { COMPARE_ROI_HEADLINE_NONZERO_ESTIMATES_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-roi-headline-nonzero-estimates-one-unsealed-not-load-failure-copy";
import { CompareRoiHeadlineDeltaPanel } from "@/app/(operator)/insights/compare-two-reviews/_sections/CompareRoiHeadlineDeltaPanel";
import { render, screen } from "@testing-library/react";

describe("CompareRoiHeadlineDeltaPanel", () => {
  it("mounts non-zero unsealed honesty beside ROI headline rows", () => {
    render(
      <CompareRoiHeadlineDeltaPanel
        showNonZeroEstimatesUnsealedHonesty
        view={{
          baseline: { label: "Baseline review", savingsLabel: "$1,000", basisFootnote: null },
          target: { label: "Updated review", savingsLabel: "$2,000", basisFootnote: null },
          nonSummingLine: "Side-by-side only — do not sum.",
        }}
      />,
    );

    expect(screen.getByTestId("compare-roi-headline-delta-panel")).toBeTruthy();
    expect(screen.getByTestId("compare-roi-headline-nonzero-estimates-one-unsealed-not-load-failure")).toHaveTextContent(
      COMPARE_ROI_HEADLINE_NONZERO_ESTIMATES_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE,
    );
  });
});
