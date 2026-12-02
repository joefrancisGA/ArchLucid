import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round196 package print body prerequisite mounted contract", () => {
  it("mounts named prerequisite lines on the package print body and meeting capture", () => {
    const source = readUiSource(
      "app/(operator)/architecture/reviews/[reviewId]/print/_sections/PackagePrintPageView.tsx",
    );
    expect(source).toContain('testIdSuffix="package-print-body"');
    expect(source).toContain('testIdSuffix="package-print-meeting-capture"');
    expect(source).toContain("package-print-body-unsealed-honesty");
    expect(source).toMatch(
      /<RunDetailDeliverablesBlockedPrerequisiteLine\b[\s\S]*?\bpackageSealed=\{false\}/,
    );
  });
});
