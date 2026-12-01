import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round186 deliverables prerequisite mounted contract", () => {
  it("mounts the named prerequisite line on the unsealed deliverables banner", () => {
    const section = readUiSource(
      "app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailArtifactsExportsSection.tsx",
    );
    expect(section).toContain("RunDetailDeliverablesBlockedPrerequisiteLine");
    expect(section).toContain("packageSealed={packageSealedForDeliverables}");
  });
});
