import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round162 light-desk mounted contract", () => {
  it("mounts cutting-edge and time-to-value on admin spine, cloud connections, diagrams queue, and Arch compare", () => {
    const selfService = readUiSource(
      "app/(operator)/administration/securenow-self-service/SecureNowSelfServicePageView.tsx",
    );
    expect(selfService).toContain("securenow-self-service-cutting-edge-substrate");
    expect(selfService).toContain("securenow-self-service-time-to-value-next-step");

    const sponsor = readUiSource("app/(operator)/administration/securenow-sponsor-path/SecureNowSponsorPathPageView.tsx");
    expect(sponsor).toContain("securenow-sponsor-path-cutting-edge-substrate");
    expect(sponsor).toContain("securenow-sponsor-path-time-to-value-next-step");

    const effort = readUiSource(
      "app/(operator)/administration/securenow-investigation-effort/SecureNowInvestigationEffortPageView.tsx",
    );
    expect(effort).toContain("securenow-investigation-effort-cutting-edge-substrate");

    const cloud = readUiSource("app/(operator)/integrations/cloud-connections/_sections/CloudConnectionsPageShell.tsx");
    expect(cloud).toContain('testId="cloud-connections-cutting-edge-substrate"');

    const firstHour = readUiSource("app/(operator)/administration/securenow-first-hour/SecureNowFirstHourPageView.tsx");
    expect(firstHour).toContain("securenow-first-hour-time-to-value-next-step");
    expect(firstHour).toContain("securenow-first-hour-cutting-edge-substrate");

    const pilot = readUiSource("app/(operator)/administration/securenow-pilot-decision/SecureNowPilotDecisionPageView.tsx");
    expect(pilot).toContain('testId="securenow-pilot-decision-cutting-edge-substrate"');

    const compare = readUiSource("app/(operator)/insights/compare-two-reviews/_sections/CompareQualityDeltaPanel.tsx");
    expect(compare).toContain("compare-quality-delta-sealed-review-buyer-path");

    const queue = readUiSource("components/infra-evidence/SecureNowQuestionQueue.tsx");
    expect(queue).toContain("securenow-question-queue-cutting-edge-substrate");

    const digests = readUiSource("components/digests/DigestsBrowseContent.tsx");
    expect(digests).toContain("digests-browse-cutting-edge-substrate");
  });
});