import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round178 gate pipeline mounted contract", () => {
  it("wires gate non-zero unsealed and pipeline incomplete on classification and treatment", () => {
    const gate = readUiSource("app/(operator)/insights/compare-two-reviews/_sections/CompareGateOutcomeDeltaPanel.tsx");
    expect(gate).toContain('data-testid="compare-gate-outcome-nonzero-one-unsealed-not-load-failure"');
    const classification = readUiSource("app/(operator)/insights/compare-two-reviews/_sections/CompareClassificationBandDeltaPanel.tsx");
    const treatment = readUiSource("app/(operator)/insights/compare-two-reviews/_sections/CompareTreatmentBandDeltaPanel.tsx");
    expect(classification).toContain("CompareVerdictPipelineIncompleteHonesty");
    expect(treatment).toContain("CompareVerdictPipelineIncompleteHonesty");
    const chrome = readUiSource("app/(operator)/insights/compare-two-reviews/_sections/CompareResultsPanelVerdictChrome.tsx");
    expect(chrome).toContain("showNonZeroUnsealedHonesty");
  });
});
