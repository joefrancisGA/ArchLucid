import { describe, expect, it } from "vitest";

import { POLICY_PACK_COVERAGE_PROOF_ITEM_ID } from "./policy-pack-coverage-proof-detail";
import { resolvePolicyPackCoverageProofDisplay } from "./policy-pack-coverage-proof-display";
import type { PreFinalizeChecklistItem } from "@/types/pre-finalize-checklist";

function baseItem(overrides: Partial<PreFinalizeChecklistItem>): PreFinalizeChecklistItem {
  return {
    itemId: POLICY_PACK_COVERAGE_PROOF_ITEM_ID,
    title: "Policy pack evaluation coverage",
    status: "Advisory",
    count: 1,
    detail: null,
    ...overrides,
  };
}

describe("resolvePolicyPackCoverageProofDisplay", () => {
  it("uses structured unprovenAgentRules when present", () => {
    const display = resolvePolicyPackCoverageProofDisplay(
      baseItem({
        policyPackCoverageProof: {
          headline: "1 assigned pack(s) lack evaluation proof.",
          agenticPolicyPackId: "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee",
          unprovenAgentRules: [
            { ruleId: "agent-registry-001", proofKind: "GPI manifest", reason: "missing surface" },
          ],
        },
      }),
    );

    expect(display?.headline).toContain("lack evaluation proof");
    expect(display?.unprovenRuleSummaries).toEqual([
      "agent-registry-001 (GPI manifest): missing surface",
    ]);
    expect(display?.agenticPolicyPackId).toBe("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
  });

  it("falls back to detail parsing when structured payload absent", () => {
    const display = resolvePolicyPackCoverageProofDisplay(
      baseItem({
        detail:
          "1 assigned pack(s) lack evaluation proof — evidence of scope, not compliance certification. Unproven rules: agent-gate-003 (SecureNow path): no finding.",
      }),
    );

    expect(display?.unprovenRuleSummaries).toContain(
      "agent-gate-003 (SecureNow path): no finding",
    );
  });
});