import { describe, expect, it } from "vitest";

import { COMPARE_GATE_OUTCOME_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-gate-outcome-nonzero-one-unsealed-not-load-failure-copy";
import { CompareGateOutcomeDeltaPanel } from "@/app/(operator)/insights/compare-two-reviews/_sections/CompareGateOutcomeDeltaPanel";
import { render, screen } from "@testing-library/react";

import { COMPARE_VERDICT_PIPELINE_INCOMPLETE_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-verdict-pipeline-incomplete-not-load-failure-copy";
import type { RunSummary } from "@/types/authority";

describe("CompareGateOutcomeDeltaPanel", () => {
  const incomplete = {
    runId: "run-1",
    projectId: "proj",
    createdUtc: "2026-01-01T00:00:00Z",
    authorityLifecyclePhase: "InProgress",
  } satisfies RunSummary;

  it("mounts pipeline incomplete on empty gate outcome path", () => {
    render(
      <CompareGateOutcomeDeltaPanel
        showEmptyNotLoadFailureHonesty
        view={null}
        baselinePickedSummary={incomplete}
        updatedPickedSummary={null}
      />,
    );
    expect(screen.getByTestId("compare-gate-outcome-empty-not-load-failure")).toBeInTheDocument();
    expect(screen.getByTestId("compare-verdict-pipeline-incomplete-not-load-failure")).toHaveTextContent(
      COMPARE_VERDICT_PIPELINE_INCOMPLETE_NOT_LOAD_FAILURE_LINE,
    );
  });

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
