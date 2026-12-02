import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round185 compare sponsor insufficient mounted contract", () => {
  it("wires insufficient finalized, sponsor lens, pickers correlation, and verdict zero paths", () => {
    const insufficient = readUiSource(
      "app/(operator)/insights/compare-two-reviews/_sections/CompareInsufficientFinalizedEmptyState.tsx",
    );
    const pickers = readUiSource(
      "app/(operator)/insights/compare-two-reviews/_sections/CompareRunPickersSection.tsx",
    );
    const verdict = readUiSource("components/compare/CompareVerdictSummary.tsx");
    const sponsor = readUiSource("components/compare/SponsorLensCompareSummaryPanel.tsx");
    expect(insufficient).toContain("compare-insufficient-finalized-pipeline-incomplete-not-load-failure");
    expect(pickers).toContain("compare-run-picker-seal-status-badge-correlation-left");
    expect(verdict).toContain("compare-verdict-zero-changes-one-unsealed-not-load-failure");
    expect(sponsor).toContain("sponsor-lens-compare-one-unsealed-not-load-failure");
  });
});
