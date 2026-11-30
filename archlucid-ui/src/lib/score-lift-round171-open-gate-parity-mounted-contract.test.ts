import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round171 open-gate parity mounted contract", () => {
  it("mounts paired substrates on partial-capture all-clear, open gate, attack path, path inspect, and cloud connections", () => {
    const needsAttention = readUiSource(
      "app/(operator)/governance/needs-attention/_sections/NeedsAttentionInboxAllClearPartialHonesty.tsx",
    );
    expect(needsAttention).toContain("needs-attention-inbox-all-clear-partial-capture-substrates");
    expect(needsAttention).toContain("needs-attention-inbox-all-clear-partial-capture-agent-readiness-substrate");

    const operatorHome = readUiSource("components/operator-home/OperatorHomeSecureNowCollectionBlockerStrip.tsx");
    expect(operatorHome).toContain("operator-home-open-gate-cutting-edge-substrate");
    expect(operatorHome).toContain("operator-home-open-gate-agent-readiness-substrate");

    const attackPath = readUiSource(
      "app/(operator)/governance/remediation-factory/RemediationFactoryAttackPathReportSection.tsx",
    );
    expect(attackPath).toContain('testId="attack-path-cutting-edge-substrate"');
    expect(attackPath).toContain('testId="attack-path-agent-readiness-substrate"');
    const idx = attackPath.indexOf('testId="attack-path-cutting-edge-substrate"');
    expect(attackPath.lastIndexOf("<>", idx)).toBeGreaterThan(-1);

    const pathInspect = readUiSource("components/security/SecurityEvidencePathInspectPanel.tsx");
    expect(pathInspect).toContain('testId="path-inspect-agent-readiness-substrate"');
    expect(pathInspect).toContain("<>");

    const cloud = readUiSource("app/(operator)/integrations/cloud-connections/_sections/CloudConnectionsPageShell.tsx");
    expect(cloud).toContain("cloud-connections-agent-readiness-substrate");
    expect(cloud).toContain("<>");
  });
});
