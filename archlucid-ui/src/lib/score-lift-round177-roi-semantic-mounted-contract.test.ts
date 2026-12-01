import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round177 roi semantic mounted contract", () => {
  it("wires ROI non-zero unsealed honesty and semantic pipeline incomplete", () => {
    const roi = readUiSource("app/(operator)/insights/compare-two-reviews/_sections/CompareRoiHeadlineDeltaPanel.tsx");
    expect(roi).toContain('data-testid="compare-roi-headline-nonzero-estimates-one-unsealed-not-load-failure"');
    const semantic = readUiSource("app/(operator)/insights/compare-two-reviews/_sections/CompareSemanticSupportBandDeltaPanel.tsx");
    expect(semantic).toContain("CompareVerdictPipelineIncompleteHonesty");
    const chrome = readUiSource("app/(operator)/insights/compare-two-reviews/_sections/CompareResultsPanelVerdictChrome.tsx");
    expect(chrome).toContain("showNonZeroEstimatesUnsealedHonesty");
    const semanticStart = chrome.indexOf("<CompareSemanticSupportBandDeltaPanel");
    expect(chrome.slice(semanticStart, semanticStart + 900)).toContain("baselinePickedSummary={leftPickedSummary}");
  });
});
