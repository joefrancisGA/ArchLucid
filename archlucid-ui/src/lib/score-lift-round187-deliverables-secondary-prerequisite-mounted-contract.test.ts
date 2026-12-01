import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

const SECONDARY_PREREQUISITE_SUFFIXES = [
  "docx",
  "request-json",
  "secondary-exports",
  "evidence-bundle",
  "bundle-zip",
  "review-export-zip",
] as const;

describe("score lift round187 deliverables secondary prerequisite mounted contract", () => {
  it("mounts named prerequisite lines beside blocked secondary export controls", () => {
    const section = readUiSource(
      "app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailArtifactsExportsSection.tsx",
    );
    for (const suffix of SECONDARY_PREREQUISITE_SUFFIXES) {
      // Allow quote style changes (' vs ") and flexible whitespace/line wrapping around '='
      expect(section).toMatch(new RegExp(`testIdSuffix\\s*=\\s*["']${suffix}["']`));
    }
    // Allow whitespace and line wrapping inside the JSX expression braces.
    expect(section).toMatch(/packageSealed\s*=\s*{\s*packageSealedForDeliverables\s*}/);
  });
});
