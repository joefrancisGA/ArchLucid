import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round179 pack execution mounted contract", () => {
  it("wires non-zero unsealed and pipeline incomplete on pack assignment and execution mode", () => {
    const pack = readUiSource("app/(operator)/insights/compare-two-reviews/_sections/ComparePackAssignmentDeltaPanel.tsx");
    const execution = readUiSource("app/(operator)/insights/compare-two-reviews/_sections/CompareExecutionModeDeltaPanel.tsx");
    expect(pack).toContain('data-testid="compare-pack-assignment-nonzero-one-unsealed-not-load-failure"');
    expect(execution).toContain('data-testid="compare-execution-mode-nonzero-one-unsealed-not-load-failure"');
    expect(pack).toContain("CompareVerdictPipelineIncompleteHonesty");
    expect(execution).toContain("CompareVerdictPipelineIncompleteHonesty");
    const chrome = readUiSource("app/(operator)/insights/compare-two-reviews/_sections/CompareResultsPanelVerdictChrome.tsx");
    expect(chrome).toContain("showNonZeroUnsealedHonesty");
    expect(chrome).toContain("baselinePickedSummary={leftPickedSummary}");
  });
});
