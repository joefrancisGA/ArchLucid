import { apiGet } from "@/lib/api/http";

export type AgenticAiMcpProofDispositionRow = {
  readonly ruleId: string;
  readonly title?: string | null;
  readonly severity?: string | null;
  readonly proofKind: string;
  readonly satisfactionSummary: string;
};

export type AgenticAiMcpRunRuleProofStatusRow = {
  readonly ruleId: string;
  readonly proofStatus: string;
  readonly reason?: string | null;
};

export type AgenticAiMcpProofDispositionCatalog = {
  readonly packDisplayName: string;
  readonly frameworkMappingDisclaimer?: string | null;
  readonly rules: readonly AgenticAiMcpProofDispositionRow[];
  readonly runId?: string | null;
  readonly runProofStatuses?: readonly AgenticAiMcpRunRuleProofStatusRow[];
};

export async function getAgenticAiMcpProofDispositionCatalog(
  runId?: string | null,
): Promise<AgenticAiMcpProofDispositionCatalog | null> {
  const trimmedRunId = runId?.trim() ?? "";
  const query = trimmedRunId.length > 0 ? `?runId=${encodeURIComponent(trimmedRunId)}` : "";

  try {
    return await apiGet<AgenticAiMcpProofDispositionCatalog>(
      `/v1/policy-packs/agentic-ai-06/proof-disposition${query}`,
    );
  } catch {
    return null;
  }
}