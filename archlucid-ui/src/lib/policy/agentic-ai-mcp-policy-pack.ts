import type { PolicyPack, PolicyPackContentDocument } from "@/types/policy-packs";

/** Matches bundled platform default display name (AI-06). */
export const AGENTIC_AI_MCP_POLICY_PACK_DISPLAY_NAME = "Agentic AI & Tool-Use Governance";

export function isAgenticAiMcpPolicyPack(
  packRecord: PolicyPack | null,
  packContent: PolicyPackContentDocument | null,
): boolean {
  const name = packRecord?.name?.trim() ?? "";

  if (name.localeCompare(AGENTIC_AI_MCP_POLICY_PACK_DISPLAY_NAME, undefined, { sensitivity: "accent" }) === 0)
    return true;

  if (name.toLowerCase().includes("agentic ai") && name.toLowerCase().includes("tool-use"))
    return true;

  const keys = packContent?.complianceRuleKeys ?? [];

  return keys.some((key) => key.trim().toLowerCase().startsWith("agent-"));
}