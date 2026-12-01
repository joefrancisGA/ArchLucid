import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round190 golden manifest error prerequisite mounted contract", () => {
  it("mounts named prerequisite lines on golden manifest export error alerts", () => {
    const source = readUiSource("components/GoldenManifestExportMenu.tsx");
    expect(source).toContain("goldenManifestExportErrorNamesPrerequisite");
    expect(source).toContain('testIdSuffix="golden-manifest-error-primary"');
    expect(source).toContain('testIdSuffix="golden-manifest-error-more-formats"');
    expect(source).toContain('data-testid="golden-manifest-export-error"');
  });
});
