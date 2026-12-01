import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round180 gate roi pipeline mounted contract", () => {
  it("wires pipeline incomplete on gate outcome and ROI headline panels", () => {
    const gate = readUiSource("app/(operator)/insights/compare-two-reviews/_sections/CompareGateOutcomeDeltaPanel.tsx");
    const roi = readUiSource("app/(operator)/insights/compare-two-reviews/_sections/CompareRoiHeadlineDeltaPanel.tsx");
    expect(gate).toContain("CompareVerdictPipelineIncompleteHonesty");
    expect(roi).toContain("CompareVerdictPipelineIncompleteHonesty");
    const chrome = readUiSource("app/(operator)/insights/compare-two-reviews/_sections/CompareResultsPanelVerdictChrome.tsx");
    expect(chrome).toContain("baselinePickedSummary={leftPickedSummary}");
  });
});
