const RESOURCE_COUNT_NOT_STORED = "Resource count was not stored.";
const PACKAGE_ID_NOT_STORED = "Architecture package identifier was not stored.";

function formatStoredResourceCount(resourceCount: number | null | undefined): string | null {
  if (typeof resourceCount !== "number" || !Number.isFinite(resourceCount) || resourceCount < 0) {
    return null;
  }

  return `${resourceCount} ${resourceCount === 1 ? "resource" : "resources"}`;
}

export function formatCloudConnectionImportSuccessMessage(
  completedLabel: "Validation" | "Collection",
  resourceCount: number | null | undefined,
  packageId: string | null | undefined,
): string {
  const resources = formatStoredResourceCount(resourceCount);
  const pkg = typeof packageId === "string" ? packageId.trim() : "";
  const completed = `${completedLabel} completed`;

  if (resources !== null && pkg.length > 0) {
    return `${completed} (${resources} imported as package ${pkg}).`;
  }

  if (pkg.length > 0) {
    return `${completed}. Package ${pkg}. ${RESOURCE_COUNT_NOT_STORED}`;
  }

  const countSentence = resources === null ? RESOURCE_COUNT_NOT_STORED : `${resources} imported.`;

  return `${completed}. ${countSentence} ${PACKAGE_ID_NOT_STORED}`;
}

export function formatTier2ConnectionValidationPackageLine(
  acceptedMessage: string,
  resourceCount: number | null | undefined,
  packageId: string | null | undefined,
): string {
  const resources = formatStoredResourceCount(resourceCount);
  const pkg = typeof packageId === "string" ? packageId.trim() : "";

  if (pkg.length > 0) {
    const packageSummary = resources === null
      ? `Package ${pkg}. ${RESOURCE_COUNT_NOT_STORED}`
      : `Package ${pkg} with ${resources}.`;

    return `${acceptedMessage} ${packageSummary}`;
  }

  if (resources !== null) {
    return `${acceptedMessage} ${resources} imported. ${PACKAGE_ID_NOT_STORED}`;
  }

  return `${acceptedMessage} ${PACKAGE_ID_NOT_STORED} ${RESOURCE_COUNT_NOT_STORED}`;
}
