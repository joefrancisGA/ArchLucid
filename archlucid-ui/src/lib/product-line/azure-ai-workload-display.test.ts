import { describe, expect, it } from "vitest";

import { resolveAzureAiWorkloadKindForResource } from "@/lib/product-line/azure-ai-workload-display";

describe("resolveAzureAiWorkloadKindForResource", () => {
  it("prefers server aiWorkloadKind when valid", () => {
    expect(
      resolveAzureAiWorkloadKindForResource(
        "aiSearchService",
        "Microsoft.CognitiveServices/accounts",
      ),
    ).toBe("aiSearchService");
  });

  it("falls back to resourceType classifier when api kind is absent", () => {
    expect(
      resolveAzureAiWorkloadKindForResource(
        null,
        "Microsoft.MachineLearningServices/workspaces",
      ),
    ).toBe("machineLearningWorkspace");
  });

  it("returns null for non-ai types", () => {
    expect(resolveAzureAiWorkloadKindForResource(null, "Microsoft.Storage/storageAccounts")).toBeNull();
  });
});