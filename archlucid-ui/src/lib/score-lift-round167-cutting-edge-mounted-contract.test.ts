import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round167 cutting-edge mounted contract", () => {
  it("routes execution-mode unavailable through substrate Auto components and remediation agent readiness pair", () => {
    const cuttingAuto = readUiSource("components/product-line/SecureNowCuttingEdgeSubstrateAuto.tsx");
    expect(cuttingAuto).toContain("SecureNowSubstrateExecutionModeUnavailableStrip");
    expect(cuttingAuto).toContain("-execution-mode-unavailable");

    const readinessAuto = readUiSource("components/product-line/SecureNowAgentReadinessSubstrateAuto.tsx");
    expect(readinessAuto).toContain("SecureNowSubstrateExecutionModeUnavailableStrip");

    const remediation = readUiSource("app/(operator)/governance/infrastructure/remediation/RemediationWorkbenchClient.tsx");
    expect(remediation).toContain('testId="infra-remediation-agent-readiness-substrate"');

    const findings = readUiSource("app/(operator)/governance/findings/GovernanceFindingsQueueHeader.tsx");
    expect(findings).toContain('testId="governance-findings-cutting-edge-substrate"');

    const overview = readUiSource("app/(operator)/governance/infrastructure/_sections/InfrastructureOverviewClient.tsx");
    expect(overview).toContain('testId="infrastructure-overview-cutting-edge-substrate"');
  });
});