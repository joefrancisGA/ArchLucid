import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round176 band unsealed mounted contract", () => {
  it("wires non-zero unsealed honesty on classification and treatment bands", () => {
    const classification = readUiSource("app/(operator)/insights/compare-two-reviews/_sections/CompareClassificationBandDeltaPanel.tsx");
    const treatment = readUiSource("app/(operator)/insights/compare-two-reviews/_sections/CompareTreatmentBandDeltaPanel.tsx");
    expect(classification).toContain('data-testid="compare-classification-band-nonzero-one-unsealed-not-load-failure"');
    expect(treatment).toContain('data-testid="compare-treatment-band-nonzero-one-unsealed-not-load-failure"');
    const chrome = readUiSource("app/(operator)/insights/compare-two-reviews/_sections/CompareResultsPanelVerdictChrome.tsx");
    const classStart = chrome.indexOf("<CompareClassificationBandDeltaPanel");
    const treatStart = chrome.indexOf("<CompareTreatmentBandDeltaPanel");
    expect(chrome.slice(classStart, classStart + 700)).toContain("showNonZeroCountsUnsealedHonesty");
    expect(chrome.slice(treatStart, treatStart + 700)).toContain("showNonZeroCountsUnsealedHonesty");
  });
});
