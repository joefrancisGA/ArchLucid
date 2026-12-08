import { apiGet } from "@/lib/api/http";

export type AgenticAiMcpProofDispositionRow = {
  readonly ruleId: string;
  readonly title?: string | null;
  readonly severity?: string | null;
  readonly proofKind: string;
  readonly satisfactionSummary: string;
};

export type AgenticAiMcpProofDispositionCatalog = {
  readonly packDisplayName: string;
  readonly frameworkMappingDisclaimer?: string | null;
  readonly rules: readonly AgenticAiMcpProofDispositionRow[];
};

export async function getAgenticAiMcpProofDispositionCatalog(): Promise<AgenticAiMcpProofDispositionCatalog | null> {
  try {
    return await apiGet<AgenticAiMcpProofDispositionCatalog>("/v1/policy-packs/agentic-ai-06/proof-disposition");
  } catch {
    return null;
  }
}