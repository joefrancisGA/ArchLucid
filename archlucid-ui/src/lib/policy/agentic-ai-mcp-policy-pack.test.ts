import { describe, expect, it } from "vitest";

import { isAgenticAiMcpPolicyPack, AGENTIC_AI_MCP_POLICY_PACK_DISPLAY_NAME } from "./agentic-ai-mcp-policy-pack";

describe("isAgenticAiMcpPolicyPack", () => {
  it("detects bundled display name", () => {
    expect(
      isAgenticAiMcpPolicyPack(
        {
          policyPackId: "pack-1",
          tenantId: "t",
          workspaceId: "w",
          projectId: "p",
          name: AGENTIC_AI_MCP_POLICY_PACK_DISPLAY_NAME,
          description: "",
          packType: "PlatformDefault",
          distributionScope: "Tenant",
          status: "Active",
          createdUtc: "2026-01-01T00:00:00.000Z",
          currentVersion: "1.0.0",
        },
        null,
      ),
    ).toBe(true);
  });

  it("detects agent-* compliance keys in pack content", () => {
    expect(
      isAgenticAiMcpPolicyPack(null, {
        complianceRuleIds: [],
        complianceRuleKeys: ["agent-registry-001"],
        alertRuleIds: [],
        compositeAlertRuleIds: [],
        advisoryDefaults: {},
        metadata: {},
      }),
    ).toBe(true);
  });
});