import { parseIsoUtcMs } from "@/lib/format-iso-utc";

export const ARTIFACT_CREATED_DATE_WAS_NOT_STORED = "Artifact date was not stored." as const;

export const ARTIFACT_CREATED_DATE_STORED_EMPTY = "Artifact date was stored empty." as const;

export const ARTIFACT_CREATED_DATE_NOT_READABLE = "Artifact date was not readable." as const;

export function formatArtifactCreatedUtcForDisplay(createdUtc: string | null | undefined): string {
  if (createdUtc === null || createdUtc === undefined) {
    return ARTIFACT_CREATED_DATE_WAS_NOT_STORED;
  }

  if (createdUtc.trim().length === 0) {
    return ARTIFACT_CREATED_DATE_STORED_EMPTY;
  }

  try {
    const parsed = parseIsoUtcMs(createdUtc);

    if (Number.isNaN(parsed)) {
      return ARTIFACT_CREATED_DATE_NOT_READABLE;
    }

    return new Date(parsed).toLocaleString(undefined, { timeZone: "UTC" });
  } catch {
    return ARTIFACT_CREATED_DATE_NOT_READABLE;
  }
}
