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

const EMPTY_PIPELINE_PANELS = [
  "CompareGateOutcomeDeltaPanel.tsx",
  "CompareRoiHeadlineDeltaPanel.tsx",
  "CompareSemanticSupportBandDeltaPanel.tsx",
  "CompareClassificationBandDeltaPanel.tsx",
  "CompareTreatmentBandDeltaPanel.tsx",
  "CompareExecutionModeDeltaPanel.tsx",
];

describe("score lift round183 compare empty pipeline mounted contract", () => {
  it("mounts pipeline incomplete on empty and non-empty paths for verdict delta panels", () => {
    for (const name of EMPTY_PIPELINE_PANELS) {
      const text = readUiSource(`app/(operator)/insights/compare-two-reviews/_sections/${name}`);
      expect(countMatches(text, "CompareVerdictPipelineIncompleteHonesty"), name).toBeGreaterThanOrEqual(2);
    }
  });
});
