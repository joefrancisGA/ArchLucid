import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

function countMatches(haystack: string, needle: string): number {
  return haystack.split(needle).length - 1;
}

describe("score lift round182 gate roi empty pipeline mounted contract", () => {
  it("mounts pipeline incomplete on non-zero and empty paths for gate and ROI", () => {
    const gate = readUiSource("app/(operator)/insights/compare-two-reviews/_sections/CompareGateOutcomeDeltaPanel.tsx");
    const roi = readUiSource("app/(operator)/insights/compare-two-reviews/_sections/CompareRoiHeadlineDeltaPanel.tsx");
    expect(countMatches(gate, "CompareVerdictPipelineIncompleteHonesty")).toBeGreaterThanOrEqual(2);
    expect(countMatches(roi, "CompareVerdictPipelineIncompleteHonesty")).toBeGreaterThanOrEqual(2);
  });
});
