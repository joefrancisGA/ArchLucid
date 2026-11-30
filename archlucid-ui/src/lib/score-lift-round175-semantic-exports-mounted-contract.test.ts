import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round175 semantic exports mounted contract", () => {
  it("mounts semantic non-zero unsealed honesty and unsealed secondary export discipline", () => {
    const panel = readUiSource("app/(operator)/insights/compare-two-reviews/_sections/CompareSemanticSupportBandDeltaPanel.tsx");
    expect(panel).toContain('data-testid="compare-semantic-support-band-nonzero-one-unsealed-not-load-failure"');
    const chrome = readUiSource("app/(operator)/insights/compare-two-reviews/_sections/CompareResultsPanelVerdictChrome.tsx");
    const start = chrome.indexOf("<CompareSemanticSupportBandDeltaPanel");
    expect(chrome.slice(start, start + 900)).toContain("showNonZeroCountsUnsealedHonesty");
    const exports = readUiSource("app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailArtifactsExportsSection.tsx");
    expect(exports).toContain('data-testid="run-detail-deliverables-secondary-exports-finalize-when-unsealed"');
  });
});
