import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round198 shareable link prerequisite mounted contract", () => {
  it("mounts the deliverables prerequisite when the share link is blocked", () => {
    const source = readUiSource("components/usability/ShareableReviewLinkButton.tsx");
    expect(source).toContain('testIdSuffix="shareable-review-link"');
    expect(source).toContain("shareable-review-link-unsealed-not-load-failure");
    expect(source).toMatch(
      /<RunDetailDeliverablesBlockedPrerequisiteLine\b[\s\S]*?\bpackageSealed=\{false\}/,
    );
  });
});
