import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round200 manifest json prerequisite mounted contract", () => {
  it("mounts deliverables prerequisite on blocked download and copy", () => {
    const download = readUiSource("components/DownloadManifestButton.tsx");
    const copy = readUiSource("components/CopyManifestButton.tsx");
    expect(download).toContain('testIdSuffix="download-manifest-json"');
    expect(copy).toContain('testIdSuffix="copy-manifest-json"');
    expect(download).toContain("download-manifest-json-unsealed-not-load-failure");
    expect(copy).toContain("copy-manifest-json-unsealed-not-load-failure");
  });
});
