import type { FindingInspectPayload } from "@/types/finding-inspect";
import { mapFindingInspectApiPayload } from "@/lib/findings/finding-inspect-payload-map";
import { formatExportSealedManifestAwareApiError } from "@/lib/api/export-sealed-manifest-conflict";
import { findingFeedbackMutationBlockedReason } from "@/lib/findings/finding-feedback-mutation-blocked-reason";
import { findingInspectBlockedReason } from "@/lib/findings/finding-inspect-blocked-reason";
import { findingLlmAuditBlockedReason } from "@/lib/findings/finding-llm-audit-blocked-reason";
import { findingMuteMutationBlockedReason } from "@/lib/findings/finding-mute-mutation-blocked-reason";
import { runFindingsCsvExportBlockedReason } from "@/lib/findings/run-findings-csv-export-blocked-reason";
import { findingExplainBlockedReason } from "@/lib/explain/finding-explain-blocked-reason";
import { findingEvidenceChainBlockedReason } from "@/lib/explain/finding-evidence-chain-blocked-reason";
import { toApiLoadFailure } from "@/lib/api-load-failure";
import { buildApiRequestErrorFromParts } from "@/lib/api-error";
import { applyCorrelationHeaders } from "@/lib/api/http";
import { apiGetSealedManifestAware } from "./api-get-sealed-manifest-aware";

import type {
  FindingEvidenceChain,
  FindingExplainability,
  FindingLlmAudit,
} from "@/types/explanation";
import {
  parseFilenameFromContentDisposition,
  triggerBrowserBlobDownload,
} from "./downloads-blob-trigger-browser";
import { assertBinaryDownloadContentType } from "./downloads-blob-trigger-guard";
import {
  apiGet,
  apiPostJson,
  ensureOidcBearerReady,
  resolveBinaryGetRequest,
  withCorrelationHeaders,
} from "./http";
import {
  encodeRequiredPathSegment,
  trimOptionalText,
  trimRequiredPathSegment,
  trimRequiredText,
} from "./api-boundary-normalization";

/** Read-model inspector: typed payload, rules, evidence citations, audit correlation (ReadAuthority). */
/** Run-scoped: GET /v1/architecture/review/{runId}/findings/{findingId}/inspect */
export type GetFindingInspectOptions = {
  /**
   * When false, omits relational PayloadJson LOB (detail first-paint). Default true keeps full typed payload.
   */
  readonly includeTypedPayload?: boolean;
};

export async function getFindingInspect(
  runId: string,
  findingId: string,
  options?: GetFindingInspectOptions,
): Promise<FindingInspectPayload> {
  const includeTypedPayload = options?.includeTypedPayload ?? true;
  const query = includeTypedPayload ? "" : "?includeTypedPayload=false";
  const encodedRunId = encodeRequiredPathSegment(runId, "runId");
  const encodedFinding = encodeRequiredPathSegment(findingId, "findingId");

  try {
    const payload = await apiGet<Record<string, unknown>>(
      `/v1/architecture/review/${encodedRunId}/findings/${encodedFinding}/inspect${query}`,
    );

    return mapFindingInspectApiPayload(payload);
  } catch (error: unknown) {
    const failure = toApiLoadFailure(error);
    const blockedReason = findingInspectBlockedReason(failure);

    throw new Error(blockedReason ?? formatExportSealedManifestAwareApiError(failure));
  }
}

/** Persisted explainability trace + narrative for a single finding (no LLM). */
export async function getFindingExplainability(runId: string, findingId: string): Promise<FindingExplainability> {
  const encodedRunId = encodeRequiredPathSegment(runId, "runId");
  const encodedFinding = encodeRequiredPathSegment(findingId, "findingId");

  try {
    return await apiGet<FindingExplainability>(
      `/v1/explain/runs/${encodedRunId}/findings/${encodedFinding}/explainability`,
    );
  } catch (error: unknown) {
    const failure = toApiLoadFailure(error);
    const blockedReason = findingExplainBlockedReason(failure);

    throw new Error(blockedReason ?? formatExportSealedManifestAwareApiError(failure));
  }
}

/** Evidence-chain pointers for one finding (ReadAuthority; architecture query surface). */
export async function getFindingEvidenceChain(runId: string, findingId: string): Promise<FindingEvidenceChain> {
  const encodedRunId = encodeRequiredPathSegment(runId, "runId");
  const encodedFinding = encodeRequiredPathSegment(findingId, "findingId");

  try {
    return await apiGet<FindingEvidenceChain>(
      `/v1/architecture/review/${encodedRunId}/findings/${encodedFinding}/evidence-chain`,
    );
  } catch (error: unknown) {
    const failure = toApiLoadFailure(error);
    const blockedReason = findingEvidenceChainBlockedReason(failure);

    throw new Error(blockedReason ?? formatExportSealedManifestAwareApiError(failure));
  }
}

/** Redacted LLM prompt/completion audit for one finding (ReadAuthority). */
export async function getFindingLlmAudit(runId: string, findingId: string): Promise<FindingLlmAudit> {
  const encodedRunId = encodeRequiredPathSegment(runId, "runId");
  const encodedFinding = encodeRequiredPathSegment(findingId, "findingId");

  try {
    return await apiGet<FindingLlmAudit>(
      `/v1/explain/runs/${encodedRunId}/findings/${encodedFinding}/llm-audit`,
    );
  } catch (error: unknown) {
    const failure = toApiLoadFailure(error);
    const blockedReason = findingLlmAuditBlockedReason(failure);

    throw new Error(blockedReason ?? formatExportSealedManifestAwareApiError(failure));
  }
}

/** Records thumbs feedback for a finding (ExecuteAuthority). */
export async function postFindingFeedback(
  runId: string,
  findingId: string,
  score: -1 | 1,
): Promise<void> {
  const encodedRunId = encodeRequiredPathSegment(runId, "runId");
  const encodedFinding = encodeRequiredPathSegment(findingId, "findingId");

  try {
    await apiPostJson(
      `/v1/explain/runs/${encodedRunId}/findings/${encodedFinding}/feedback`,
      { score },
    );
  } catch (error: unknown) {
    const failure = toApiLoadFailure(error);
    const blockedReason = findingFeedbackMutationBlockedReason(failure);

    throw new Error(blockedReason ?? formatExportSealedManifestAwareApiError(failure));
  }
}

/** Records thumbs feedback via the architecture surface (ExecuteAuthority). */
export async function postArchitectureFindingFeedback(
  runId: string,
  findingId: string,
  isHelpful: boolean,
  comment?: string,
): Promise<void> {
  const encodedFinding = encodeRequiredPathSegment(findingId, "findingId");
  const normalizedRunId = trimRequiredText(runId, "runId");

  try {
    await apiPostJson(`/v1/architecture/finding/${encodedFinding}/feedback`, {
      runId: normalizedRunId,
      isHelpful,
      // A blank comment is sent as null, the same as no comment.
      comment: trimOptionalText(comment) ?? null,
    });
  } catch (error: unknown) {
    const failure = toApiLoadFailure(error);
    const blockedReason = findingFeedbackMutationBlockedReason(failure);

    throw new Error(blockedReason ?? formatExportSealedManifestAwareApiError(failure));
  }
}

/** Downloads findings CSV for a run (browser only). */
export async function downloadRunFindingsCsv(runId: string): Promise<void> {
  if (typeof window === "undefined") {
    throw new Error("downloadRunFindingsCsv is only available in the browser.");
  }

  const normalizedRunId = trimRequiredPathSegment(runId, "runId");

  await ensureOidcBearerReady();
  const path = `/v1/architecture/review/${encodeURIComponent(normalizedRunId)}/findings/export/csv`;
  const { url, headers } = await resolveBinaryGetRequest(path);
  const requestHeaders = withCorrelationHeaders(new Headers(headers));
  requestHeaders.set("Accept", "text/csv");
  const { headers: correlatedHeaders, correlationId } = applyCorrelationHeaders(requestHeaders);
  const response = await fetch(url, { cache: "no-store", headers: correlatedHeaders });

  if (!response.ok) {
    const text = await response.text();
    const failure = toApiLoadFailure(buildApiRequestErrorFromParts(response, text, correlationId));
    const blockedReason = runFindingsCsvExportBlockedReason(failure);

    throw new Error(blockedReason ?? formatExportSealedManifestAwareApiError(failure));
  }

  assertBinaryDownloadContentType(response, ["text/csv"]);

  const blob = await response.blob();
  const fileName =
    parseFilenameFromContentDisposition(response.headers.get("Content-Disposition")) ??
    `architecture-run-${normalizedRunId}-findings.csv`;

  await triggerBrowserBlobDownload(blob, fileName);
}

/** Mutes a finding for a run (ExecuteAuthority); persists to relational findings snapshot. */
export async function postFindingMute(
  runId: string,
  findingId: string,
  reason: string,
): Promise<void> {
  const encodedFinding = encodeRequiredPathSegment(findingId, "findingId");
  const normalizedRunId = trimRequiredText(runId, "runId");
  // The API rejects a blank reason, so stop here instead of posting one.
  const normalizedReason = trimRequiredText(reason, "reason");

  try {
    await apiPostJson(`/v1/findings/${encodedFinding}/mute`, {
      runId: normalizedRunId,
      reason: normalizedReason,
    });
  } catch (error: unknown) {
    const failure = toApiLoadFailure(error);
    const blockedReason = findingMuteMutationBlockedReason(failure);

    throw new Error(blockedReason ?? formatExportSealedManifestAwareApiError(failure));
  }
}

export { deleteFindingMute } from "@/lib/findings/finding-unmute-client";
