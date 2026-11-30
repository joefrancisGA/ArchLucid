import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round174 deliverables compare mounted contract", () => {
  it("mounts unsealed deliverables finalize and compare quality delta pipeline honesty", () => {
    const exports = readUiSource("app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailArtifactsExportsSection.tsx");
    expect(exports).toContain('data-testid="run-detail-deliverables-primary-export-finalize-when-unsealed"');
    const panel = readUiSource("app/(operator)/insights/compare-two-reviews/_sections/CompareQualityDeltaPanel.tsx");
    expect(panel).toContain('data-testid="compare-quality-delta-nonzero-one-unsealed-not-load-failure"');
    expect(panel).toContain("CompareVerdictPipelineIncompleteHonesty");
    const chrome = readUiSource("app/(operator)/insights/compare-two-reviews/_sections/CompareResultsPanelVerdictChrome.tsx");
    const start = chrome.indexOf("<CompareQualityDeltaPanel");
    expect(start).toBeGreaterThan(-1);
    const slice = chrome.slice(start, start + 800);
    expect(slice).toContain("baselinePickedSummary={leftPickedSummary}");
    expect(slice).toContain("updatedPickedSummary={rightPickedSummary}");
  });
});
