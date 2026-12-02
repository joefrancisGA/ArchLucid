import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round199 decision receipt prerequisite mounted contract", () => {
  it("mounts deliverables prerequisite on blocked committed-run decision receipt export", () => {
    const source = readUiSource("components/draft-intake/DecisionReceiptExportButton.tsx");
    expect(source).toContain('testIdSuffix="decision-receipt-export"');
    expect(source).toContain("decision-receipt-export-unsealed-not-load-failure");
    expect(source).toMatch(
      /<RunDetailDeliverablesBlockedPrerequisiteLine\b[\s\S]*?\bpackageSealed=\{false\}/,
    );
  });
});
