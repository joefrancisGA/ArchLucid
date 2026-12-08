/** Mirrors `ArchLucid.Core.InfraEvidence.AzureAiWorkloadKindWireNames` for operator UI (FND-185). */
export type AzureAiWorkloadKindWireName =
  | "cognitiveServicesAccount"
  | "machineLearningWorkspace"
  | "aiSearchService";

/** Mirrors `ArchLucid.Core.InfraEvidence.AzureAiWorkloadClassifier` for operator UI gating. */
export function tryClassifyAzureAiWorkloadResourceType(
  resourceType: string | null | undefined,
): AzureAiWorkloadKindWireName | null {
  if (resourceType == null) {
    return null;
  }

  const normalized = resourceType.trim().toLowerCase();

  if (normalized.length === 0) {
    return null;
  }

  if (normalized === "microsoft.cognitiveservices/accounts") {
    return "cognitiveServicesAccount";
  }

  if (normalized === "microsoft.machinelearningservices/workspaces") {
    return "machineLearningWorkspace";
  }

  if (normalized === "microsoft.search/searchservices") {
    return "aiSearchService";
  }

  return null;
}

export function isAzureAiWorkloadResourceType(resourceType: string | null | undefined): boolean {
  return tryClassifyAzureAiWorkloadResourceType(resourceType) != null;
}