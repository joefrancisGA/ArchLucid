import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round169 infra-ask substrate mounted contract", () => {
  it("groups Infrastructure Ask substrates and pairs agent readiness on light-desk surfaces", () => {
    const ask = readUiSource("app/(operator)/governance/infrastructure/ask/InfrastructureAskClient.tsx");
    expect(ask).toContain('testId="infra-ask-agent-readiness-substrate"');
    expect(ask).toContain('testId="infra-ask-cutting-edge-substrate"');
    const askFragmentStart = ask.indexOf('testId="infra-ask-agent-readiness-substrate"');
    const askFragmentOpen = ask.lastIndexOf("<>", askFragmentStart);
    const askFragmentClose = ask.indexOf("</>", askFragmentStart);
    expect(askFragmentOpen).toBeGreaterThan(-1);
    expect(askFragmentClose).toBeGreaterThan(askFragmentOpen);
    expect(ask.slice(askFragmentOpen, askFragmentClose)).toContain('testId="infra-ask-cutting-edge-substrate"');

    const surfaces: Array<{ readonly file: string; readonly agentTestId: string }> = [
      {
        file: "app/(operator)/administration/connection-status/AdministrationConnectionStatusPageClient.tsx",
        agentTestId: "administration-connection-status-agent-readiness-substrate",
      },
      {
        file: "app/(operator)/insights/workspace-health/_sections/WorkspaceHealthPageView.tsx",
        agentTestId: "workspace-health-agent-readiness-substrate",
      },
      {
        file: "app/(operator)/governance/needs-attention/_sections/NeedsAttentionInboxAllClearPartialHonesty.tsx",
        agentTestId: "needs-attention-inbox-all-clear-agent-readiness-substrate",
      },
      {
        file: "app/(operator)/governance/infrastructure/_sections/InfrastructureOverviewClient.tsx",
        agentTestId: "infrastructure-overview-agent-readiness-substrate",
      },
    ];

    for (const surface of surfaces) {
      const source = readUiSource(surface.file);
      expect(source).toContain(`testId="${surface.agentTestId}"`);
      expect(source).toContain("SecureNowAgentReadinessSubstrateAuto");
    }

    const overview = readUiSource("app/(operator)/governance/infrastructure/_sections/InfrastructureOverviewClient.tsx");
    expect(overview).toContain('testId="infrastructure-overview-cutting-edge-substrate"');
  });
});
