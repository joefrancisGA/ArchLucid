import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round193 manifest detail bundle prerequisite mounted contract", () => {
  it("mounts named prerequisite line on blocked manifest detail bundle export", () => {
    const source = readUiSource("components/ManifestDetailBundleExportButton.tsx");
    expect(source).toContain("RunDetailDeliverablesBlockedPrerequisiteLine");
    expect(source).toContain('testIdSuffix="manifest-detail-bundle"');
    expect(source).toContain('data-testid="manifest-detail-bundle-export-blocked-reason"');
    expect(source).toContain("runCollateralExportBlockedBecauseUnsealed");
  });
});
