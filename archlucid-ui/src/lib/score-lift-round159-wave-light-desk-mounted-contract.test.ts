import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round159 light-desk mounted contract", () => {
  it("mounts cutting-edge, TTV, drift Ask scope, drawer partial capture, and commerce honesty from the top-12 batch", () => {
    const remediation = readUiSource(
      "app/(operator)/governance/infrastructure/remediation/RemediationWorkbenchClient.tsx",
    );
    expect(remediation).toContain('testId="infra-remediation-cutting-edge-substrate"');

    const drift = readUiSource("app/(operator)/governance/infrastructure/drift/DriftWorkbenchClient.tsx");
    expect(drift).toContain('testId="infra-drift-cutting-edge-substrate"');

    const explorer = readUiSource(
      "app/(operator)/governance/infrastructure/resources/ResourcesExplorerClient.tsx",
    );
    expect(explorer).toContain('testId="infra-resource-explorer-cutting-edge-substrate"');

    const terraform = readUiSource(
      "app/(operator)/governance/infrastructure/terraform/TerraformWorkbenchClient.tsx",
    );
    expect(terraform).toContain('testId="infra-terraform-cutting-edge-substrate"');

    const diagramReconcile = readUiSource(
      "app/(operator)/governance/infrastructure/diagram-reconcile/DiagramReconcileWorkbenchClient.tsx",
    );
    expect(diagramReconcile).toContain("SecureNowAdminSecondCapturePathDeltaStrip");

    const templateCopy = readUiSource("lib/product-line/securenow-accelerator-template-richness-honesty-copy.ts");
    expect(templateCopy).toContain("fixture-path-04");

    const quote = readUiSource(
      "app/(operator)/administration/securenow-quote-packet/SecureNowQuotePacketPageView.tsx",
    );
    expect(quote).toContain('data-testid="securenow-quote-packet-checkout-honesty"');

    const needsAttention = readUiSource(
      "app/(operator)/governance/needs-attention/_sections/NeedsAttentionInboxAllClearPartialHonesty.tsx",
    );
    expect(needsAttention).toContain("SecureNowTimeToValueNextStepAuto");
    expect(needsAttention).toContain("needs-attention-inbox-all-clear-time-to-value-next-step");

    const pathInspect = readUiSource("components/security/SecurityEvidencePathInspectPanel.tsx");
    expect(pathInspect).toContain('data-testid="security-evidence-path-explanation-citation-count"');

    const ask = readUiSource("app/(operator)/governance/infrastructure/ask/InfrastructureAskClient.tsx");
    expect(ask).toContain("infra-ask-drift-topic-scope");
    expect(ask).toContain("infrastructure-ask-drawer-partial-capture");
    expect(ask).toContain('testId="infra-ask-cutting-edge-substrate"');
  });
});
