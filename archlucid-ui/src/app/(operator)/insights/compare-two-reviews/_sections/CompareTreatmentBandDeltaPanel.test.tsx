import { describe, expect, it } from "vitest";

import { CompareTreatmentBandDeltaPanel } from "@/app/(operator)/insights/compare-two-reviews/_sections/CompareTreatmentBandDeltaPanel";
import { COMPARE_TREATMENT_BAND_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-treatment-band-nonzero-one-unsealed-not-load-failure-copy";
import { render, screen } from "@testing-library/react";

const counts = { decisionGrade: 1, checklist: 0, demotedToChecklist: 0 };

describe("CompareTreatmentBandDeltaPanel", () => {
  it("mounts non-zero unsealed honesty beside treatment counts", () => {
    render(
      <CompareTreatmentBandDeltaPanel
        showNonZeroCountsUnsealedHonesty
        view={{
          baseline: { label: "Baseline review", counts, summaryLine: "Promoted 1" },
          target: { label: "Updated review", counts, summaryLine: "Promoted 1" },
        }}
      />,
    );

    expect(screen.getByTestId("compare-treatment-band-nonzero-one-unsealed-not-load-failure")).toHaveTextContent(
      COMPARE_TREATMENT_BAND_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE,
    );
  });
});
