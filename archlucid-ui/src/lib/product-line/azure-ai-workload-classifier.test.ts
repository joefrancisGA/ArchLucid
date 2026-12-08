import { describe, expect, it } from "vitest";

import { isAzureAiWorkloadResourceType } from "@/lib/product-line/azure-ai-workload-classifier";

describe("azure-ai-workload-classifier", () => {
  it("accepts cognitive services accounts", () => {
    expect(isAzureAiWorkloadResourceType("Microsoft.CognitiveServices/accounts")).toBe(true);
  });

  it("rejects storage accounts", () => {
    expect(isAzureAiWorkloadResourceType("Microsoft.Storage/storageAccounts")).toBe(false);
    expect(isAzureAiWorkloadResourceType(null)).toBe(false);
  });
});