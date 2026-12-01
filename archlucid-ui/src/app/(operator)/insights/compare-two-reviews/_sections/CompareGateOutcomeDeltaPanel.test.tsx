import { describe, expect, it } from "vitest";

import { COMPARE_GATE_OUTCOME_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-gate-outcome-nonzero-one-unsealed-not-load-failure-copy";
import { CompareGateOutcomeDeltaPanel } from "@/app/(operator)/insights/compare-two-reviews/_sections/CompareGateOutcomeDeltaPanel";
import { render, screen } from "@testing-library/react";

describe("CompareGateOutcomeDeltaPanel", () => {
  it("mounts non-zero unsealed honesty when gate outcomes exist", () => {
    render(
      <CompareGateOutcomeDeltaPanel
        showNonZeroUnsealedHonesty
        view={{
          changed: false,
          baseline: { label: "Baseline review", gateLabel: "Feasible" },
          target: { label: "Updated review", gateLabel: "Feasible" },
        }}
      />,
    );

    expect(screen.getByTestId("compare-gate-outcome-nonzero-one-unsealed-not-load-failure")).toHaveTextContent(
      COMPARE_GATE_OUTCOME_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE,
    );
  });
});
