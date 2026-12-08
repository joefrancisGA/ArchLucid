import type { components } from "@/lib/openapi-schemas";

export type PreFinalizeChecklistItemStatus = components["schemas"]["PreFinalizeChecklistItemStatus"];

type PreFinalizeChecklistItemSchema = components["schemas"]["PreFinalizeChecklistItem"];

/** Present on policy-pack-coverage-proof rows once OpenAPI snapshot is regen'd; optional for forward-compat. */
type PolicyPackCoverageProofChecklistPayload = {
  headline?: string | null;
  unprovenAgentRules?: readonly {
    ruleId: string;
    proofKind: string;
    reason?: string | null;
  }[];
};

export type PreFinalizeChecklistItem = PreFinalizeChecklistItemSchema &
  Required<Pick<PreFinalizeChecklistItemSchema, "itemId" | "title" | "status" | "count">> & {
    policyPackCoverageProof?: PolicyPackCoverageProofChecklistPayload | null;
  };

type PreFinalizeChecklistResultSchema = components["schemas"]["PreFinalizeChecklistResult"];

export type PreFinalizeChecklistResult = Omit<PreFinalizeChecklistResultSchema, "items"> &
  Required<
    Pick<
      PreFinalizeChecklistResultSchema,
      "runId" | "readyToFinalize" | "advisoryCount" | "blockingCount" | "preCommitGateEnabled"
    >
  > & {
    items: PreFinalizeChecklistItem[];
  };
