import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round192 audit click prerequisite mounted contract", () => {
  it("gates the click-time prerequisite on unsealed or finalize blocks", () => {
    const source = readUiSource("components/runs/RunScopedAuditExportButton.tsx");
    expect(source).toContain("runScopedAuditExportClickNamesPrerequisite");
    expect(source).toContain('setClickBlockKind("other")');
    expect(source).toContain('setClickBlockKind("finalize")');
    expect(source).toContain('testIdSuffix="run-scoped-audit-export-click"');
  });
});
