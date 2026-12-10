import { POLICY_PACK_COVERAGE_PROOF_ITEM_ID } from "@/lib/governance/policy-pack-coverage-proof-detail";
import type { PreFinalizeChecklistItem } from "@/types/pre-finalize-checklist";

import {
  parsePolicyPackCoverageProofDetail,
  type PolicyPackCoverageProofDetailParts,
} from "./policy-pack-coverage-proof-detail";

export type PolicyPackCoverageProofDisplay = PolicyPackCoverageProofDetailParts & {
  readonly agenticPolicyPackId?: string | null;
};

type PolicyPackUnprovenAgentRule = NonNullable<
  NonNullable<PreFinalizeChecklistItem["policyPackCoverageProof"]>["unprovenAgentRules"]
>[number];

function formatUnprovenRuleRow(row: PolicyPackUnprovenAgentRule): string {
  const reason = row.reason?.trim() ?? "";

  if (reason.length > 0)
    return `${row.ruleId} (${row.proofKind}): ${reason}`;

  return `${row.ruleId} (${row.proofKind})`;
}

/** Prefer structured API payload; fall back to legacy Detail parsing. */
export function resolvePolicyPackCoverageProofDisplay(
  item: PreFinalizeChecklistItem,
): PolicyPackCoverageProofDisplay | null {
  if (item.itemId !== POLICY_PACK_COVERAGE_PROOF_ITEM_ID)
    return null;

  const structured = item.policyPackCoverageProof;

  if (structured?.unprovenAgentRules && structured.unprovenAgentRules.length > 0) {
    return {
      headline: structured.headline?.trim() || parsePolicyPackCoverageProofDetail(item.detail)?.headline || item.detail?.trim() || "",
      unprovenRuleSummaries: structured.unprovenAgentRules.map(formatUnprovenRuleRow),
      agenticPolicyPackId: structured.agenticPolicyPackId?.trim() || null,
    };
  }

  if (structured?.headline?.trim()) {
    return {
      headline: structured.headline.trim(),
      unprovenRuleSummaries: [],
      agenticPolicyPackId: structured.agenticPolicyPackId?.trim() || null,
    };
  }

  return parsePolicyPackCoverageProofDetail(item.detail);
}