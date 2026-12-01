import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round194 compare export prerequisite mounted contract", () => {
  it("mounts named prerequisite lines on blocked compare exports", () => {
    const source = readUiSource(
      "app/(operator)/insights/compare-two-reviews/_sections/CompareResultsPanelDiffStack.tsx",
    );
    expect(source).toContain('testIdSuffix="compare-manifest-export"');
    expect(source).toContain('testIdSuffix="compare-end-to-end-export"');

    // More resilient than pinning a specific local variable name/expression.
    expect(source).toMatch(
      /<RunDetailDeliverablesBlockedPrerequisiteLine\b[\s\S]*?\bpackageSealed=\{/,
    );
  });
});
