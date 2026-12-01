import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

function countJsxTagMounts(source: string, componentName: string): number {
  // Count JSX render sites only (e.g. `<CompareVerdictPipelineIncompleteHonesty ... />`)
  // so imports and other identifier references don't satisfy the contract.
  const re = new RegExp(String.raw`<\s*${componentName}\b`, "g");
  return source.match(re)?.length ?? 0;
}

describe("score lift round182 gate roi empty pipeline mounted contract", () => {
  it("mounts pipeline incomplete on non-zero and empty paths for gate and ROI", () => {
    const gate = readUiSource("app/(operator)/insights/compare-two-reviews/_sections/CompareGateOutcomeDeltaPanel.tsx");
    const roi = readUiSource("app/(operator)/insights/compare-two-reviews/_sections/CompareRoiHeadlineDeltaPanel.tsx");
    expect(countJsxTagMounts(gate, "CompareVerdictPipelineIncompleteHonesty")).toBeGreaterThanOrEqual(2);
    expect(countJsxTagMounts(roi, "CompareVerdictPipelineIncompleteHonesty")).toBeGreaterThanOrEqual(2);
  });
});
