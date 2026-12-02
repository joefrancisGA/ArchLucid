import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round197 meeting packet share prerequisite mounted contract", () => {
  it("mounts working-view honesty and share-review prerequisite when unsealed", () => {
    const packet = readUiSource("components/reviews/ReviewMeetingPacketButton.tsx");
    const share = readUiSource("components/ShareReviewPackageButton.tsx");

    expect(packet).toContain("review-meeting-packet-working-view-");
    expect(packet).toContain("REVIEW_MEETING_PACKET_WORKING_VIEW_NOT_PACKET_ARTIFACT_LINE");
    expect(share).toContain('testIdSuffix="share-review-package"');
    expect(share).toContain("share-review-package-unsealed-not-load-failure");
  });
});
