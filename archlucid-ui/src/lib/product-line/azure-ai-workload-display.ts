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

const AI_WORKLOAD_KIND_WIRE_NAMES: ReadonlySet<AzureAiWorkloadKindWireName> = new Set([
  "cognitiveServicesAccount",
  "machineLearningWorkspace",
  "aiSearchService",
]);

/** Prefer server-classified `aiWorkloadKind`; fall back to client classifier on `resourceType`. */
export function resolveAzureAiWorkloadKindForResource(
  apiAiWorkloadKind: string | null | undefined,
  resourceType: string | null | undefined,
): AzureAiWorkloadKindWireName | null {
  if (apiAiWorkloadKind != null && AI_WORKLOAD_KIND_WIRE_NAMES.has(apiAiWorkloadKind as AzureAiWorkloadKindWireName)) {
    return apiAiWorkloadKind as AzureAiWorkloadKindWireName;
  }

  return tryClassifyAzureAiWorkloadResourceType(resourceType);
}