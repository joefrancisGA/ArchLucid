import { describe, expect, it } from "vitest";

import { ComparePackAssignmentDeltaPanel } from "@/app/(operator)/insights/compare-two-reviews/_sections/ComparePackAssignmentDeltaPanel";
import { COMPARE_PACK_ASSIGNMENT_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-pack-assignment-nonzero-one-unsealed-not-load-failure-copy";
import { render, screen } from "@testing-library/react";

describe("ComparePackAssignmentDeltaPanel", () => {
  it("mounts non-zero unsealed honesty beside pack assignment lines", () => {
    render(
      <ComparePackAssignmentDeltaPanel
        showNonZeroUnsealedHonesty
        view={{
          baseline: { label: "Baseline review", summaryLine: "pack-a@1" },
          target: { label: "Updated review", summaryLine: "pack-b@2" },
          changed: true,
          wk21Line: "wk21",
        }}
      />,
    );

    expect(screen.getByTestId("compare-pack-assignment-nonzero-one-unsealed-not-load-failure")).toHaveTextContent(
      COMPARE_PACK_ASSIGNMENT_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE,
    );
  });
});
