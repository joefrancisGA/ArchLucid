import {
  type AzureAiWorkloadKindWireName,
  tryClassifyAzureAiWorkloadResourceType,
} from "@/lib/product-line/azure-ai-workload-classifier";

const AI_WORKLOAD_KIND_LABELS: Record<AzureAiWorkloadKindWireName, string> = {
  cognitiveServicesAccount: "Azure OpenAI / Foundry account",
  machineLearningWorkspace: "Azure ML workspace",
  aiSearchService: "AI Search",
};

export function azureAiWorkloadKindLabel(
  kind: AzureAiWorkloadKindWireName | null | undefined,
): string | null {
  if (kind == null) {
    return null;
  }

  return AI_WORKLOAD_KIND_LABELS[kind] ?? "AI workload";
}

export function azureAiWorkloadLabelForResourceType(
  resourceType: string | null | undefined,
): string | null {
  const kind = tryClassifyAzureAiWorkloadResourceType(resourceType);

  return azureAiWorkloadKindLabel(kind);
}