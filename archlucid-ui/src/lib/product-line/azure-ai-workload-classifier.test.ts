import { describe, expect, it } from "vitest";

import {
  isAzureAiWorkloadResourceType,
  tryClassifyAzureAiWorkloadResourceType,
} from "@/lib/product-line/azure-ai-workload-classifier";

describe("azure-ai-workload-classifier", () => {
  it("accepts cognitive services accounts", () => {
    expect(isAzureAiWorkloadResourceType("Microsoft.CognitiveServices/accounts")).toBe(true);
    expect(tryClassifyAzureAiWorkloadResourceType("Microsoft.CognitiveServices/accounts")).toBe(
      "cognitiveServicesAccount",
    );
  });

  it("rejects storage accounts and child cognitive types", () => {
    expect(isAzureAiWorkloadResourceType("Microsoft.Storage/storageAccounts")).toBe(false);
    expect(isAzureAiWorkloadResourceType(null)).toBe(false);
    expect(tryClassifyAzureAiWorkloadResourceType("microsoft.cognitiveservices/accounts/deployments")).toBeNull();
  });
});