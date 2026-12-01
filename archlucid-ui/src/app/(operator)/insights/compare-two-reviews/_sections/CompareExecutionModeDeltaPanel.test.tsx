import { describe, expect, it } from "vitest";

import { CompareExecutionModeDeltaPanel } from "@/app/(operator)/insights/compare-two-reviews/_sections/CompareExecutionModeDeltaPanel";
import { COMPARE_EXECUTION_MODE_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-execution-mode-nonzero-one-unsealed-not-load-failure-copy";
import { render, screen } from "@testing-library/react";

describe("CompareExecutionModeDeltaPanel", () => {
  it("mounts non-zero unsealed honesty beside execution mode labels", () => {
    render(
      <CompareExecutionModeDeltaPanel
        showNonZeroUnsealedHonesty
        view={{
          baseline: { label: "Baseline review", modeLabel: "Batch" },
          target: { label: "Updated review", modeLabel: "Interactive" },
          changed: true,
          advisoryParagraph: null,
        }}
      />,
    );

    expect(screen.getByTestId("compare-execution-mode-nonzero-one-unsealed-not-load-failure")).toHaveTextContent(
      COMPARE_EXECUTION_MODE_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE,
    );
  });
});
