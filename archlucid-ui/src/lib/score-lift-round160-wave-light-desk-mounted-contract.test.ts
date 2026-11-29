import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round160 light-desk mounted contract", () => {
  it("mounts cutting-edge substrate and time-to-value on remaining light-desk surfaces", () => {
    const diagrams = readUiSource("app/(operator)/governance/infrastructure/diagrams/DiagramsWorkbenchClient.tsx");
    expect(diagrams).toContain('testId="infra-diagrams-cutting-edge-substrate"');

    const declared = readUiSource(
      "app/(operator)/governance/infrastructure/declared-connections/DeclaredConnectionsWorkbenchClient.tsx",
    );
    expect(declared).toContain('testId="infra-declared-connections-cutting-edge-substrate"');

    const hub = readUiSource("app/(operator)/governance/infrastructure/resources/[cloudResourceId]/ResourceHubClient.tsx");
    expect(hub).toContain('testId="infra-resource-hub-cutting-edge-substrate"');

    const overview = readUiSource("app/(operator)/governance/infrastructure/_sections/InfrastructureOverviewClient.tsx");
    expect(overview).toContain('testId="infrastructure-overview-cutting-edge-substrate"');

    const assigned = readUiSource("app/(operator)/governance/findings/GovernanceAssignedToMePathInspectSection.tsx");
    expect(assigned).toContain('testId="governance-assigned-path-inspect-cutting-edge-substrate"');

    const walks = readUiSource("app/(operator)/administration/securenow-scenario-walks/SecureNowScenarioWalksPageView.tsx");
    expect(walks).toContain("SecureNowTimeToValueNextStepAuto");
    expect(walks).toContain("securenow-scenario-walks-time-to-value-next-step");
    expect(walks).toContain("SECURENOW_SAMPLE_FOURTH_FIXTURE_SECTION_ID");
  });
});
