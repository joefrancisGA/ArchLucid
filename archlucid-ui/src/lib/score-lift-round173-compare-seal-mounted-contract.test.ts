import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

import { ARCHITECTURE_COMPARE_DELTA_COUNTS_TWO_SEALED_FOOTNOTE } from "@/lib/architecture/compare-delta-counts-two-sealed-footnote-copy";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round173 compare seal mounted contract", () => {
  it("mounts two-sealed footnote beside compare verdict delta counts", () => {
    const verdict = readUiSource("components/compare/CompareVerdictSummary.tsx");
    expect(verdict).toContain("ARCHITECTURE_COMPARE_DELTA_COUNTS_TWO_SEALED_FOOTNOTE");
    expect(verdict).toContain('data-testid="compare-verdict-delta-counts-two-sealed"');
    expect(verdict).toContain(ARCHITECTURE_COMPARE_DELTA_COUNTS_TWO_SEALED_FOOTNOTE.slice(0, 24));
    const addRemoveIdx = verdict.indexOf('data-testid="compare-verdict-add-remove-two-sealed-not-load-failure"');
    const footnoteIdx = verdict.indexOf('data-testid="compare-verdict-delta-counts-two-sealed"');
    expect(footnoteIdx).toBeGreaterThan(-1);
    expect(addRemoveIdx).toBeGreaterThan(footnoteIdx);
  });
});
