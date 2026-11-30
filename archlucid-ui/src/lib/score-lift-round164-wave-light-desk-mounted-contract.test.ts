import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round164 light-desk mounted contract", () => {
  it("mounts TTV, marketability, agent readiness, and compare governance buyer path on post-163 surfaces", () => {
    const reviewer = readUiSource(
      "app/(operator)/administration/securenow-reviewer-packet/SecureNowReviewerPacketPageView.tsx",
    );
    expect(reviewer).toContain("securenow-reviewer-packet-time-to-value-next-step");

    const returnReasons = readUiSource(
      "app/(operator)/administration/securenow-return-reasons/SecureNowReturnReasonsPageView.tsx",
    );
    expect(returnReasons).toContain("securenow-return-reasons-time-to-value-next-step");

    const readout = readUiSource("app/(operator)/administration/securenow-readout-pack/SecureNowReadoutPackPageView.tsx");
    expect(readout).toContain("securenow-readout-pack-time-to-value-next-step");

    const selfService = readUiSource(
      "app/(operator)/administration/securenow-self-service/SecureNowSelfServicePageView.tsx",
    );
    expect(selfService).toContain("securenow-self-service-marketability-buyer-path");

    const firstHour = readUiSource("app/(operator)/administration/securenow-first-hour/SecureNowFirstHourPageView.tsx");
    expect(firstHour).toContain("securenow-first-hour-marketability-buyer-path");

    const accelerator = readUiSource(
      "app/(operator)/administration/securenow-accelerator-index/SecureNowAcceleratorIndexPageView.tsx",
    );
    expect(accelerator).toContain("securenow-accelerator-index-marketability-buyer-path");

    const walks = readUiSource("app/(operator)/administration/securenow-scenario-walks/SecureNowScenarioWalksPageView.tsx");
    expect(walks).toContain("securenow-scenario-walks-marketability-buyer-path");

    const digests = readUiSource("components/digests/DigestsBrowseContent.tsx");
    expect(digests).toContain("digests-browse-agent-readiness-substrate");

    const queue = readUiSource("components/infra-evidence/SecureNowQuestionQueue.tsx");
    expect(queue).toContain("securenow-question-queue-agent-readiness-substrate");

    const gov = readUiSource("app/(operator)/insights/compare-two-reviews/_sections/CompareGovernanceDiffPanel.tsx");
    expect(gov).toContain("compare-governance-diff-sealed-review-buyer-path");
  });
});
