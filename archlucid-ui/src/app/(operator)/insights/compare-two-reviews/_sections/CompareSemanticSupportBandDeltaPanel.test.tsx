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

import { COMPARE_VERDICT_PIPELINE_INCOMPLETE_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-verdict-pipeline-incomplete-not-load-failure-copy";
import type { RunSummary } from "@/types/authority";

describe("CompareSemanticSupportBandDeltaPanel", () => {
  const incomplete = {
    runId: "run-1",
    projectId: "proj",
    createdUtc: "2026-01-01T00:00:00Z",
    authorityLifecyclePhase: "InProgress",
  } satisfies RunSummary;

  it("mounts pipeline incomplete on zero-counts unsealed empty path", () => {
    render(
      <CompareSemanticSupportBandDeltaPanel
        showZeroCountsUnsealedHonesty
        view={null}
        baselinePickedSummary={incomplete}
        updatedPickedSummary={null}
      />,
    );
    expect(screen.getByTestId("compare-semantic-support-band-zero-counts-one-unsealed")).toBeTruthy();
    expect(screen.getByTestId("compare-verdict-pipeline-incomplete-not-load-failure")).toHaveTextContent(
      COMPARE_VERDICT_PIPELINE_INCOMPLETE_NOT_LOAD_FAILURE_LINE,
    );
  });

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
