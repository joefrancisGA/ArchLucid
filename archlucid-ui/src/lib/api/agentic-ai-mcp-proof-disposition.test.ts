import { describe, expect, it, vi } from "vitest";

import { getAgenticAiMcpProofDispositionCatalog } from "./agentic-ai-mcp-proof-disposition";

vi.mock("@/lib/api/http", () => ({
  apiGet: vi.fn(),
}));

import { apiGet } from "@/lib/api/http";

describe("getAgenticAiMcpProofDispositionCatalog", () => {
  it("calls static catalog without query when runId is empty", async () => {
    vi.mocked(apiGet).mockResolvedValue({ packDisplayName: "AI-06", rules: [] });

    await getAgenticAiMcpProofDispositionCatalog("   ");

    expect(apiGet).toHaveBeenCalledWith("/v1/policy-packs/agentic-ai-06/proof-disposition");
  });

  it("appends runId query when review is scoped", async () => {
    vi.mocked(apiGet).mockResolvedValue({
      packDisplayName: "AI-06",
      rules: [],
      runId: "22222222-2222-2222-2222-222222222222",
      runProofStatuses: [],
    });

    await getAgenticAiMcpProofDispositionCatalog("22222222-2222-2222-2222-222222222222");

    expect(apiGet).toHaveBeenCalledWith(
      "/v1/policy-packs/agentic-ai-06/proof-disposition?runId=22222222-2222-2222-2222-222222222222",
    );
  });
});