import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round181 picker provenance mounted contract", () => {
  it("wires picker seal badges and provenance unsealed pipeline", () => {
    const pickers = readUiSource("app/(operator)/insights/compare-two-reviews/_sections/CompareRunPickersSection.tsx");
    expect(pickers).toContain("CompareRunPickerSealStatusBadge");
    expect(pickers).toContain("compare-run-picker-seal-status-badge-left");
    const provenance = readUiSource("app/(operator)/insights/compare-two-reviews/_sections/CompareProvenanceDeltaBand.tsx");
    expect(provenance).toContain('data-testid="compare-provenance-delta-nonzero-one-unsealed-not-load-failure"');
    expect(provenance).toContain("CompareVerdictPipelineIncompleteHonesty");
    const pack = readUiSource("app/(operator)/insights/compare-two-reviews/_sections/ComparePackAssignmentDeltaPanel.tsx");
    expect(pack).toContain("CompareVerdictPipelineIncompleteHonesty");
  });
});
