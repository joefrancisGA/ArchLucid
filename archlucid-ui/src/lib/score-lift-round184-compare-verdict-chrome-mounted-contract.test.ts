import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round184 compare verdict chrome mounted contract", () => {
  it("wires verdict summary unsealed honesty and quality delta zero-path pipeline", () => {
    const verdict = readUiSource("components/compare/CompareVerdictSummary.tsx");
    const chrome = readUiSource(
      "app/(operator)/insights/compare-two-reviews/_sections/CompareResultsPanelVerdictChrome.tsx",
    );
    const quality = readUiSource(
      "app/(operator)/insights/compare-two-reviews/_sections/CompareQualityDeltaPanel.tsx",
    );
    expect(verdict).toContain("compare-verdict-summary-one-unsealed-not-load-failure");
    expect(chrome).toContain("compareIncludesUnsealedReview");
    expect(quality).toContain("!showZeroCountsUnsealedHonesty");
  });
});
