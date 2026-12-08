/** Mirrors `ArchLucid.Core.InfraEvidence.AzureAiWorkloadClassifier` for operator UI gating. */
export function isAzureAiWorkloadResourceType(resourceType: string | null | undefined): boolean {
  if (resourceType == null) {
    return false;
  }

  const normalized = resourceType.trim();

  if (normalized.length === 0) {
    return false;
  }

  return (
    normalized.toLowerCase() === "microsoft.cognitiveservices/accounts"
    || normalized.toLowerCase() === "microsoft.machinelearningservices/workspaces"
    || normalized.toLowerCase() === "microsoft.search/searchservices"
  );
}