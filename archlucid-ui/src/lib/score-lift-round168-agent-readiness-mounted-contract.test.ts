import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round168 agent-readiness mounted contract", () => {
  it("pairs agent readiness beside cutting-edge on infra evidence workbenches", () => {
    const surfaces: Array<{ readonly file: string; readonly agentTestId: string }> = [
      {
        file: "app/(operator)/governance/infrastructure/drift/DriftWorkbenchClient.tsx",
        agentTestId: "infra-drift-agent-readiness-substrate",
      },
      {
        file: "app/(operator)/governance/infrastructure/diagrams/DiagramsWorkbenchClient.tsx",
        agentTestId: "infra-diagrams-agent-readiness-substrate",
      },
      {
        file: "app/(operator)/governance/infrastructure/terraform/TerraformWorkbenchClient.tsx",
        agentTestId: "infra-terraform-agent-readiness-substrate",
      },
      {
        file: "app/(operator)/governance/infrastructure/resources/ResourcesExplorerClient.tsx",
        agentTestId: "infra-resource-explorer-agent-readiness-substrate",
      },
      {
        file: "app/(operator)/governance/infrastructure/remediation/RemediationWorkbenchClient.tsx",
        agentTestId: "infra-remediation-agent-readiness-substrate",
      },
      {
        file: "app/(operator)/governance/infrastructure/diagram-reconcile/DiagramReconcileWorkbenchClient.tsx",
        agentTestId: "infra-diagram-reconcile-agent-readiness-substrate",
      },
      {
        file: "app/(operator)/governance/infrastructure/resources/[cloudResourceId]/ResourceHubClient.tsx",
        agentTestId: "infra-resource-hub-agent-readiness-substrate",
      },
      {
        file: "app/(operator)/governance/infrastructure/declared-connections/DeclaredConnectionsWorkbenchClient.tsx",
        agentTestId: "infra-declared-connections-agent-readiness-substrate",
      },
      {
        file: "app/(operator)/governance/infrastructure/_sections/InfrastructureOverviewClient.tsx",
        agentTestId: "infrastructure-overview-agent-readiness-substrate",
      },
      {
        file: "components/security/SecurityEvidencePathInspectPanel.tsx",
        agentTestId: "path-inspect-agent-readiness-substrate",
      },
      {
        file: "app/(operator)/governance/remediation-factory/RemediationFactoryClient.tsx",
        agentTestId: "remediation-ranked-paths-agent-readiness-substrate",
      },
      {
        file: "app/(operator)/governance/findings/GovernanceFindingsQueueHeader.tsx",
        agentTestId: "governance-findings-agent-readiness-substrate",
      },
      {
        file: "app/(operator)/governance/findings/GovernanceAssignedToMePathInspectSection.tsx",
        agentTestId: "governance-assigned-path-inspect-agent-readiness-substrate",
      },
    ];

    for (const surface of surfaces) {
      const source = readUiSource(surface.file);
      expect(source).toContain(`testId="${surface.agentTestId}"`);
      expect(source).toContain("SecureNowAgentReadinessSubstrateAuto");
    }

    const remediation = readUiSource(
      "app/(operator)/governance/infrastructure/remediation/RemediationWorkbenchClient.tsx",
    );
    expect(remediation).toContain("<>");
    expect(remediation).not.toContain(
      'import { SecureNowAgentReadinessSubstrateAuto } from "@/components/product-line/SecureNowAgentReadinessSubstrateAuto";\nimport { SecureNowAgentReadinessSubstrateAuto }',
    );
  });
});