import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round191 run scoped audit prerequisite mounted contract", () => {
  it("mounts named prerequisite lines on blocked run-scoped audit export", () => {
    const source = readUiSource("components/runs/RunScopedAuditExportButton.tsx");
    expect(source).toContain("RunDetailDeliverablesBlockedPrerequisiteLine");
    expect(source).toContain('testIdSuffix="run-scoped-audit-export"');
    expect(source).toContain('testIdSuffix="run-scoped-audit-export-click"');
    expect(source).toContain("runCollateralExportBlockedBecauseUnsealed");
  });
});
