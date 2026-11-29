import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round163 light-desk mounted contract", () => {
  it("mounts cutting-edge, time-to-value, agent readiness, and marketability on post-162 procurement and governance surfaces", () => {
    const quote = readUiSource(
      "app/(operator)/administration/securenow-quote-packet/SecureNowQuotePacketPageView.tsx",
    );
    expect(quote).toContain("securenow-quote-packet-cutting-edge-substrate");
    expect(quote).toContain("securenow-quote-packet-time-to-value-next-step");

    const reviewer = readUiSource(
      "app/(operator)/administration/securenow-reviewer-packet/SecureNowReviewerPacketPageView.tsx",
    );
    expect(reviewer).toContain("securenow-reviewer-packet-cutting-edge-substrate");

    const spine = readUiSource("app/(operator)/administration/securenow-pilot-spine/SecureNowPilotSpinePageView.tsx");
    expect(spine).toContain("securenow-pilot-spine-cutting-edge-substrate");
    expect(spine).toContain("securenow-pilot-spine-time-to-value-next-step");

    const connectionStatus = readUiSource(
      "app/(operator)/administration/connection-status/AdministrationConnectionStatusPageClient.tsx",
    );
    expect(connectionStatus).toContain("administration-connection-status-time-to-value-next-step");

    const workspaceHealth = readUiSource("app/(operator)/insights/workspace-health/_sections/WorkspaceHealthPageView.tsx");
    expect(workspaceHealth).toContain("workspace-health-time-to-value-next-step");

    const cloud = readUiSource("app/(operator)/integrations/cloud-connections/_sections/CloudConnectionsPageShell.tsx");
    expect(cloud).toContain("cloud-connections-agent-readiness-substrate");

    const sponsor = readUiSource("app/(operator)/administration/securenow-sponsor-path/SecureNowSponsorPathPageView.tsx");
    expect(sponsor).toContain("securenow-sponsor-path-marketability-buyer-path");

    const effort = readUiSource(
      "app/(operator)/administration/securenow-investigation-effort/SecureNowInvestigationEffortPageView.tsx",
    );
    expect(effort).toContain("securenow-investigation-effort-marketability-buyer-path");

    const pilotDecision = readUiSource(
      "app/(operator)/administration/securenow-pilot-decision/SecureNowPilotDecisionPageView.tsx",
    );
    expect(pilotDecision).toContain("securenow-pilot-decision-time-to-value-next-step");

    const compareGov = readUiSource(
      "app/(operator)/insights/compare-two-reviews/_sections/CompareGovernanceDiffEmptyPartialHonesty.tsx",
    );
    expect(compareGov).toContain("compare-governance-diff-empty-sealed-review-buyer-path");
  });
});
