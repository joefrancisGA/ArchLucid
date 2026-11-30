import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round166 light-desk mounted contract", () => {
  it("mounts assess-missing, report export empty, verdict pipeline, and collapsed picker discipline", () => {
    const coveragePanel = readUiSource("components/infra-evidence/OperationalDependencyCoveragePanel.tsx");
    expect(coveragePanel).toContain("operational-dependency-coverage-assessment-missing-not-load-failure");
    expect(coveragePanel).toContain("operational-dependency-coverage-report-export-empty-not-load-failure");
    expect(coveragePanel).toContain("operational-dependency-coverage-empty-targets-partial-capture");

    const verdict = readUiSource("components/compare/CompareVerdictSummary.tsx");
    expect(verdict).toContain("CompareVerdictPipelineIncompleteHonesty");

    const pickers = readUiSource("app/(operator)/insights/compare-two-reviews/_sections/CompareRunPickersSection.tsx");
    expect(pickers).toContain("compare-change-reviews-collapsed-finalized-discipline");
  });
});