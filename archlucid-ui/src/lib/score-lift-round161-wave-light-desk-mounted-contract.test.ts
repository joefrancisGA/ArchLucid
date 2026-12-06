import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round161 light-desk mounted contract", () => {
  it("mounts cutting-edge and time-to-value on post-160 administration and governance surfaces", () => {
    const connectionStatus = readUiSource(
      "app/(operator)/administration/connection-status/AdministrationConnectionStatusPageClient.tsx",
    );
    expect(connectionStatus).toContain('testId="administration-connection-status-cutting-edge-substrate"');

    const workspaceHealth = readUiSource("app/(operator)/insights/workspace-health/_sections/WorkspaceHealthPageView.tsx");
    expect(workspaceHealth).toContain('testId="workspace-health-cutting-edge-substrate"');

    const pilotDecision = readUiSource(
      "app/(operator)/administration/securenow-pilot-decision/SecureNowPilotDecisionPageView.tsx",
    );
    expect(pilotDecision).toContain('testId="securenow-pilot-decision-cutting-edge-substrate"');

    const overview = readUiSource("app/(operator)/governance/infrastructure/_sections/InfrastructureOverviewClient.tsx");
    expect(overview).toContain('testId="infrastructure-overview-cutting-edge-substrate"');

    const diagramReconcile = readUiSource(
      "app/(operator)/governance/infrastructure/diagram-reconcile/DiagramReconcileWorkbenchClient.tsx",
    );
    expect(diagramReconcile).toContain('testId="infra-diagram-reconcile-cutting-edge-substrate"');

    const firstHour = readUiSource("app/(operator)/administration/securenow-first-hour/SecureNowFirstHourPageView.tsx");
    expect(firstHour).toContain("securenow-first-hour-time-to-value-next-step");

    const findingsHeader = readUiSource("app/(operator)/governance/findings/GovernanceFindingsQueueHeader.tsx");
    expect(findingsHeader).toContain('testId="governance-findings-cutting-edge-substrate"');

    const needsAttention = readUiSource(
      "app/(operator)/governance/needs-attention/_sections/NeedsAttentionInboxAllClearPartialHonesty.tsx",
    );
    expect(needsAttention).toContain("needs-attention-inbox-all-clear-cutting-edge-substrate");
  });
});
