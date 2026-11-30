import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round170 admin AR mounted contract", () => {
  it("pairs agent readiness beside cutting-edge on SecureNow administration spine pages", () => {
    const surfaces: Array<{ readonly file: string; readonly agentTestId: string }> = [
      { file: "app/(operator)/administration/securenow-accelerator-index/SecureNowAcceleratorIndexPageView.tsx", agentTestId: "securenow-accelerator-index-agent-readiness-substrate" },
      { file: "app/(operator)/administration/securenow-accessibility/SecureNowAccessibilityPageView.tsx", agentTestId: "securenow-accessibility-agent-readiness-substrate" },
      { file: "app/(operator)/administration/securenow-compliance-notes/SecureNowComplianceNotesPageView.tsx", agentTestId: "securenow-compliance-notes-agent-readiness-substrate" },
      { file: "app/(operator)/administration/securenow-first-hour/SecureNowFirstHourPageView.tsx", agentTestId: "securenow-first-hour-agent-readiness-substrate" },
      { file: "app/(operator)/administration/securenow-investigation-effort/SecureNowInvestigationEffortPageView.tsx", agentTestId: "securenow-investigation-effort-agent-readiness-substrate" },
      { file: "app/(operator)/administration/securenow-pilot-decision/SecureNowPilotDecisionPageView.tsx", agentTestId: "securenow-pilot-decision-agent-readiness-substrate" },
      { file: "app/(operator)/administration/securenow-pilot-spine/SecureNowPilotSpinePageView.tsx", agentTestId: "securenow-pilot-spine-agent-readiness-substrate" },
      { file: "app/(operator)/administration/securenow-quote-packet/SecureNowQuotePacketPageView.tsx", agentTestId: "securenow-quote-packet-agent-readiness-substrate" },
      { file: "app/(operator)/administration/securenow-readout-pack/SecureNowReadoutPackPageView.tsx", agentTestId: "securenow-readout-pack-agent-readiness-substrate" },
      { file: "app/(operator)/administration/securenow-return-reasons/SecureNowReturnReasonsPageView.tsx", agentTestId: "securenow-return-reasons-agent-readiness-substrate" },
      { file: "app/(operator)/administration/securenow-reviewer-packet/SecureNowReviewerPacketPageView.tsx", agentTestId: "securenow-reviewer-packet-agent-readiness-substrate" },
      { file: "app/(operator)/administration/securenow-scenario-walks/SecureNowScenarioWalksPageView.tsx", agentTestId: "securenow-scenario-walks-agent-readiness-substrate" },
      { file: "app/(operator)/administration/securenow-self-service/SecureNowSelfServicePageView.tsx", agentTestId: "securenow-self-service-agent-readiness-substrate" },
      { file: "app/(operator)/administration/securenow-sponsor-path/SecureNowSponsorPathPageView.tsx", agentTestId: "securenow-sponsor-path-agent-readiness-substrate" },
    ];

    for (const surface of surfaces) {
      const source = readUiSource(surface.file);
      const cuttingEdgeId = surface.agentTestId.replace("-agent-readiness-substrate", "-cutting-edge-substrate");
      expect(source).toContain(`testId="${surface.agentTestId}"`);
      expect(source).toContain(`testId="${cuttingEdgeId}"`);
      expect(source).toContain("SecureNowAgentReadinessSubstrateAuto");
      expect(source).toContain("SecureNowCuttingEdgeSubstrateAuto");
    }
  });
});
