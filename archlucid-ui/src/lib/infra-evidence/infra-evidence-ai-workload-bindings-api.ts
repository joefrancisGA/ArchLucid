import { proxyJsonGet } from "@/lib/proxy-json-client";
import { toApiLoadFailure } from "@/lib/api-load-failure";

export type AiWorkloadIdentityBindingRow = {
  azureResourceId: string;
  aiWorkloadKind: string;
  hasIdentityBinding: boolean;
  identityAzureResourceId: string | null;
  identityBindingProvenance: string | null;
};

function encodeSnapshotId(snapshotId: string): string {
  const trimmed = snapshotId.trim();

  if (trimmed.length === 0) {
    throw new Error("snapshotId is required.");
  }

  return encodeURIComponent(trimmed);
}

function mapBindingRow(raw: Record<string, unknown>): AiWorkloadIdentityBindingRow | null {
  const azureResourceId = typeof raw.azureResourceId === "string" ? raw.azureResourceId.trim() : "";

  if (azureResourceId.length === 0) {
    return null;
  }

  const aiWorkloadKind = typeof raw.aiWorkloadKind === "string" ? raw.aiWorkloadKind.trim() : "";

  if (aiWorkloadKind.length === 0) {
    return null;
  }

  return {
    azureResourceId,
    aiWorkloadKind,
    hasIdentityBinding: raw.hasIdentityBinding === true,
    identityAzureResourceId: typeof raw.identityAzureResourceId === "string" ? raw.identityAzureResourceId : null,
    identityBindingProvenance:
      typeof raw.identityBindingProvenance === "string" ? raw.identityBindingProvenance : null,
  };
}

export async function fetchAiWorkloadIdentityBindings(
  snapshotId: string,
): Promise<AiWorkloadIdentityBindingRow[]> {
  try {
    const raw = await proxyJsonGet<{
      snapshotId?: string;
      items?: Record<string, unknown>[];
    }>(
      `/api/proxy/v1/infra-evidence/snapshots/${encodeSnapshotId(snapshotId)}/ai-workload-identity-bindings`,
      { cache: "no-store" },
    );

    if (!Array.isArray(raw.items)) {
      return [];
    }

    return raw.items.flatMap((item) => {
      if (item === null || typeof item !== "object" || Array.isArray(item)) {
        return [];
      }

      const mapped = mapBindingRow(item);

      return mapped != null ? [mapped] : [];
    });
  } catch (error) {
    throw toApiLoadFailure(error);
  }
}