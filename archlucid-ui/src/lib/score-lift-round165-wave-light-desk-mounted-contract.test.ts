import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round165 light-desk mounted contract", () => {
  it("mounts operational dependency coverage and compare picker finalized discipline on post-164 surfaces", () => {
    const coveragePanel = readUiSource("components/infra-evidence/OperationalDependencyCoveragePanel.tsx");
    expect(coveragePanel).toContain("operational-dependency-coverage-unavailable-not-load-failure");
    expect(coveragePanel).toContain("operational-dependency-coverage-empty-targets-not-load-failure");

    const pickers = readUiSource("app/(operator)/insights/compare-two-reviews/_sections/CompareRunPickersSection.tsx");
    expect(pickers).toContain("compare-run-picker-finalized-discipline-left");
    expect(pickers).toContain("CompareRunPickerFinalizedDiscipline");

    const compareForm = readUiSource("app/(operator)/insights/compare-two-reviews/_sections/CompareForm.tsx");
    expect(compareForm).toContain("leftPickedSummary={leftPickedSummary}");
  });
});