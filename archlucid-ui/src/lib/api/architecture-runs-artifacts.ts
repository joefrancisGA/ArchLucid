import type { ArtifactDescriptor, ManifestSummary } from "@/types/authority";

import {
  type ApiGetOptions,
  ensureOidcBearerReady,
  resolveBinaryGetRequest,
  withCorrelationHeaders,
} from "./http";
import { apiGetSealedManifestAware } from "./api-get-sealed-manifest-aware";
import { formatExportSealedManifestAwareApiError } from "@/lib/api/export-sealed-manifest-conflict";
import { exportRecordBlockedReason } from "@/lib/exports/export-record-blocked-reason";
import { manifestSummaryReadBlockedReason } from "@/lib/governance/manifest-summary-read-blocked-reason";
import { toApiLoadFailure } from "@/lib/api-load-failure";
import { buildApiRequestErrorFromParts } from "@/lib/api-error";
import { applyCorrelationHeaders } from "@/lib/api/http";
import { encodeRequiredPathSegment } from "./api-boundary-normalization";

/** Builds the path for one artifact. A blank manifest id or artifact id throws before any request is sent. */
function artifactPath(manifestId: string, artifactId: string): string {
  const encodedManifestId = encodeRequiredPathSegment(manifestId, "manifestId");
  const encodedArtifactId = encodeRequiredPathSegment(artifactId, "artifactId");

  return `/v1/artifacts/signed-review-records/${encodedManifestId}/artifact/${encodedArtifactId}`;
}

/** Fetches golden manifest summary (decision count, warnings, status, etc.). */
export async function getManifestSummary(
  manifestId: string,
  options?: { readonly scopeHeaders?: Record<string, string> },
): Promise<ManifestSummary> {
  const encodedManifestId = encodeRequiredPathSegment(manifestId, "manifestId");

  try {
    return await apiGetSealedManifestAware<ManifestSummary>(
      `/v1/authority/signed-review-records/${encodedManifestId}/summary`,
      options,
    );
  } catch (error: unknown) {
    const failure = toApiLoadFailure(error);
    const blockedReason = manifestSummaryReadBlockedReason(failure);

    throw new Error(blockedReason ?? formatExportSealedManifestAwareApiError(failure));
  }
}

/** Lists all synthesized artifacts for a manifest (metadata only, no binary content). */
export async function listArtifacts(
  manifestId: string,
  options?: ApiGetOptions,
): Promise<ArtifactDescriptor[]> {
  return apiGetSealedManifestAware<ArtifactDescriptor[]>(
    `/v1/artifacts/signed-review-records/${encodeRequiredPathSegment(manifestId, "manifestId")}`,
    options,
  );
}

/** JSON metadata for one artifact (no binary download). */
export async function getArtifactDescriptor(
  manifestId: string,
  artifactId: string,
): Promise<ArtifactDescriptor> {
  return apiGetSealedManifestAware<ArtifactDescriptor>(`${artifactPath(manifestId, artifactId)}/descriptor`);
}

/** In-shell preview cap; artifacts larger than this are truncated for the review panel. */
const DEFAULT_ARTIFACT_PREVIEW_MAX_BYTES = 2 * 1024 * 1024;

/** Result of fetching artifact binary content and decoding it as UTF-8 for in-shell preview. */
export type ArtifactContentFetchResult = {
  text: string;
  contentType: string;
  byteLength: number;
  truncated: boolean;
};

/**
 * Fetches artifact bytes from the download endpoint and decodes as UTF-8 for in-shell review.
 * Large artifacts are truncated deterministically for the preview panel (download remains full file).
 */
export async function fetchArtifactContentUtf8(
  manifestId: string,
  artifactId: string,
  maxBytes: number = DEFAULT_ARTIFACT_PREVIEW_MAX_BYTES,
): Promise<ArtifactContentFetchResult> {
  const path = artifactPath(manifestId, artifactId);

  await ensureOidcBearerReady();
  const { url, headers } = await resolveBinaryGetRequest(path);
  const requestHeaders = withCorrelationHeaders(headers);
  const { headers: correlatedHeaders, correlationId } = applyCorrelationHeaders(requestHeaders);
  const response = await fetch(url, {
    cache: "no-store",
    headers: correlatedHeaders,
  });

  if (!response.ok) {
    const text = await response.text();
    const failure = toApiLoadFailure(buildApiRequestErrorFromParts(response, text, correlationId));
    const blockedReason = exportRecordBlockedReason(failure);

    throw new Error(blockedReason ?? formatExportSealedManifestAwareApiError(failure));
  }

  const rawContentType = response.headers.get("content-type")?.trim() ?? "";
  const contentType =
    rawContentType.length > 0 ? rawContentType : "Content type was not stored on this artifact response.";
  const buffer = await response.arrayBuffer();
  const byteLength = buffer.byteLength;
  let truncated = false;
  let slice = buffer;

  if (byteLength > maxBytes) {
    truncated = true;
    slice = buffer.slice(0, maxBytes);
  }

  // An artificial byte cap can land inside a valid sequence. Do not flush that partial character.
  const text = new TextDecoder("utf-8", { fatal: false }).decode(slice, { stream: truncated });

  return {
    text,
    contentType,
    byteLength,
    truncated,
  };
}
