import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round189 golden manifest prerequisite mounted contract", () => {
  it("mounts named prerequisite lines on blocked golden manifest export controls", () => {
    const source = readUiSource("components/GoldenManifestExportMenu.tsx");
    expect(source).toContain("RunDetailDeliverablesBlockedPrerequisiteLine");
    expect(source).toContain('testIdSuffix="golden-manifest-primary"');
    expect(source).toContain('testIdSuffix="golden-manifest-more-formats"');
    expect(source).toContain("packageSealed={packageSealedForGoldenExport}");
    expect(source).toContain("goldenManifestExportControlsBlocked");
  });
});
