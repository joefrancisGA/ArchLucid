/** Matches `SecureNowArchitectConstants.AiAgentExposureMetadataKey` on the API. */
export const SECURENOW_AI_AGENT_EXPOSURE_METADATA_KEY = "aiAgentExposure";

/** Matches `SecureNowArchitectConstants.AiRetrievalStoreWriteExposureMetadataKey`. */
export const SECURENOW_AI_RETRIEVAL_STORE_WRITE_EXPOSURE_METADATA_KEY = "aiRetrievalStoreWriteExposure";

/** Matches `SecureNowArchitectConstants.AiEgressExposureMetadataKey`. */
export const SECURENOW_AI_EGRESS_EXPOSURE_METADATA_KEY = "aiEgressExposure";

/** Matches `SecureNowArchitectConstants.AiDeclaredInfluenceExposureMetadataKey`. */
export const SECURENOW_AI_DECLARED_INFLUENCE_EXPOSURE_METADATA_KEY = "aiDeclaredInfluenceExposure";

export const SECURENOW_AI_AGENT_EXPOSURE_STATUS_LABEL = "AI agent exposure";

export const SECURENOW_AI_RETRIEVAL_WRITE_EXPOSURE_STATUS_LABEL = "Retrieval store write exposure";

export const SECURENOW_AI_EGRESS_EXPOSURE_STATUS_LABEL = "AI egress exposure";

export const SECURENOW_AI_DECLARED_INFLUENCE_EXPOSURE_STATUS_LABEL = "Declared influence exposure";

export type OperationalFindingMetadataRow = {
  readonly metadataKey?: string | null;
  readonly metadataValue?: string | null;
};

export function isSecureNowAiAgentExposureMetadataValue(value: string | null | undefined): boolean {
  return value?.trim().toLowerCase() === "true";
}

export function operationalFindingMetadataFlag(
  metadata: ReadonlyArray<OperationalFindingMetadataRow> | null | undefined,
  key: string,
): boolean {
  if (metadata == null || metadata.length === 0) {
    return false;
  }

  const row = metadata.find((entry) => entry.metadataKey === key);

  return isSecureNowAiAgentExposureMetadataValue(row?.metadataValue);
}

export function isSecureNowAiAgentExposureFinding(
  input: {
    readonly title?: string | null;
    readonly metadata?: ReadonlyArray<OperationalFindingMetadataRow> | null;
  },
): boolean {
  if (operationalFindingMetadataFlag(input.metadata, SECURENOW_AI_AGENT_EXPOSURE_METADATA_KEY)) {
    return true;
  }

  const title = input.title?.trim() ?? "";

  return title.toLowerCase().startsWith("ai agent exposure:");
}

export function isSecureNowAiRetrievalStoreWriteExposureFinding(
  metadata: ReadonlyArray<OperationalFindingMetadataRow> | null | undefined,
): boolean {
  return operationalFindingMetadataFlag(metadata, SECURENOW_AI_RETRIEVAL_STORE_WRITE_EXPOSURE_METADATA_KEY);
}

export function isSecureNowAiEgressExposureFinding(
  input: {
    readonly title?: string | null;
    readonly metadata?: ReadonlyArray<OperationalFindingMetadataRow> | null;
  },
): boolean {
  if (operationalFindingMetadataFlag(input.metadata, SECURENOW_AI_EGRESS_EXPOSURE_METADATA_KEY)) {
    return true;
  }

  const title = input.title?.trim() ?? "";

  return title.toLowerCase().startsWith("ai egress exposure:");
}

export function isSecureNowAiDeclaredInfluenceExposureFinding(
  input: {
    readonly title?: string | null;
    readonly metadata?: ReadonlyArray<OperationalFindingMetadataRow> | null;
  },
): boolean {
  if (operationalFindingMetadataFlag(input.metadata, SECURENOW_AI_DECLARED_INFLUENCE_EXPOSURE_METADATA_KEY)) {
    return true;
  }

  const title = input.title?.trim() ?? "";

  return title.toLowerCase().startsWith("declared influence exposure:");
}