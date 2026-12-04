import { afterEach, describe, expect, it } from "vitest";

import {
  IMPACT_PREVIEW_LAST_BASELINE_PAIR_STORAGE_KEY,
  readImpactPreviewLastBaselinePair,
  writeImpactPreviewLastBaselinePair,
} from "@/lib/impact-preview/impact-preview-last-baseline-pair-storage";

describe("impact-preview-last-baseline-pair-storage", () => {
  afterEach(() => {
    window.localStorage.removeItem(IMPACT_PREVIEW_LAST_BASELINE_PAIR_STORAGE_KEY);
  });

  it("round-trips a baseline and candidate pair", () => {
    window.localStorage.removeItem(IMPACT_PREVIEW_LAST_BASELINE_PAIR_STORAGE_KEY);
    writeImpactPreviewLastBaselinePair({
      baselineRunId: "run-baseline",
      candidateRunId: "candidate-1",
    });

    expect(readImpactPreviewLastBaselinePair()).toEqual({
      baselineRunId: "run-baseline",
      candidateRunId: "candidate-1",
    });
  });

  it("preserves the last complete comparison when a new candidate is still blank", () => {
    const saved = { baselineRunId: "run-baseline", candidateRunId: "candidate-1" };
    writeImpactPreviewLastBaselinePair(saved);

    writeImpactPreviewLastBaselinePair({
      baselineRunId: "run-next",
      candidateRunId: "   ",
    });

    expect(readImpactPreviewLastBaselinePair()).toEqual(saved);
  });
});
