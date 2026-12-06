import type {
  DecisionProvenanceGraph,
  RunDetail,
} from "@/types/authority";
import type { RunExplanationSummary } from "@/types/explanation";
import type { ArchitectureRunProvenanceGraph } from "@/types/architecture-provenance";
import type {
  AgentExecutionTraceListPayload,
  AgentOutputEvaluationSummaryPayload,
  RunRetrievalGroundingPayload,
} from "@/types/agent-forensics";
import type { components } from "@/lib/openapi-schemas";

import { formatExportSealedManifestAwareApiError } from "@/lib/api/export-sealed-manifest-conflict";
import { runExplanationSummaryBlockedReason } from "@/lib/explain/run-explanation-summary-blocked-reason";
import { isLiveAuthorityRunId } from "@/lib/operator-static-demo/run-scoped-live-api";
import { runAgentForensicsBlockedReason } from "@/lib/runs/run-agent-forensics-blocked-reason";
import { runDetailBlockedReason } from "@/lib/runs/run-detail-blocked-reason";
import { runManifestReadBlockedReason } from "@/lib/runs/run-manifest-read-blocked-reason";
import { runProvenanceBlockedReason } from "@/lib/provenance/run-provenance-blocked-reason";
import { runRationaleBlockedReason } from "@/lib/runs/run-rationale-blocked-reason";
import { runRetrievalGroundingBlockedReason } from "@/lib/runs/run-retrieval-grounding-blocked-reason";
import { toApiLoadFailure } from "@/lib/api-load-failure";

import {
  type ApiGetOptions,
  type ApiResponseWithTrace,
  apiGet,
  apiGetJsonWithTrace,
} from "./http";
import { apiGetSealedManifestAware } from "./api-get-sealed-manifest-aware";
import type { RunToolInvocationForensicsPayload } from "./architecture-runs-read-types";
import {
  encodeRequiredPathSegment,
  positiveIntegerOrDefault,
  trimRequiredPathSegment,
} from "./api-boundary-normalization";

/** Linkage graph + trace timeline for a coordinator architecture run. */
export async function getArchitectureRunProvenance(
  runId: string,
): Promise<ArchitectureRunProvenanceGraph> {
  try {
    return await apiGetSealedManifestAware<ArchitectureRunProvenanceGraph>(
      `/v1/architecture/reviews/${encodeRequiredPathSegment(runId, "runId")}/provenance`,
    );
  } catch (error: unknown) {
    const failure = toApiLoadFailure(error);
    const blockedReason = runProvenanceBlockedReason(failure);

    throw new Error(blockedReason ?? formatExportSealedManifestAwareApiError(failure));
  }
}

/** Fetches the full run detail envelope (run metadata, snapshots, manifest, trace, bundle). */
export async function getRunDetail(
  runId: string,
  options?: ApiGetOptions,
): Promise<ApiResponseWithTrace<RunDetail>> {
  const normalizedRunId = trimRequiredPathSegment(runId, "runId");

  if (!isLiveAuthorityRunId(normalizedRunId)) {
    throw new Error(`Run id "${normalizedRunId}" is not a live authority key.`);
  }

  try {
    const data = await apiGet<RunDetail>(`/v1/runs/${encodeURIComponent(normalizedRunId)}`, options);

    return { data, traceId: null };
  } catch (error: unknown) {
    const failure = toApiLoadFailure(error);
    const blockedReason = runDetailBlockedReason(failure);

    throw new Error(blockedReason ?? formatExportSealedManifestAwareApiError(failure));
  }
}

/** Structural provenance graph for a completed authority run (422 if snapshots incomplete). */
export async function getRunProvenance(runId: string): Promise<DecisionProvenanceGraph> {
  try {
    return await apiGet<DecisionProvenanceGraph>(
      `/v1/runs/${encodeRequiredPathSegment(runId, "runId")}/review-trail/provenance`,
    );
  } catch (error: unknown) {
    const failure = toApiLoadFailure(error);
    const blockedReason = runProvenanceBlockedReason(failure);

    throw new Error(blockedReason ?? formatExportSealedManifestAwareApiError(failure));
  }
}

/** Paginated agent execution traces (LLM audit rows) for a coordinator architecture run. */
export async function getRunTraces(
  runId: string,
  pageNumber = 1,
  pageSize = 50,
): Promise<AgentExecutionTraceListPayload> {
  const q = new URLSearchParams();
  q.set("pageNumber", String(positiveIntegerOrDefault(pageNumber, 1)));
  q.set("pageSize", String(positiveIntegerOrDefault(pageSize, 50)));

  try {
    return await apiGetSealedManifestAware<AgentExecutionTraceListPayload>(
      `/v1/architecture/review/${encodeRequiredPathSegment(runId, "runId")}/traces?${q}`,
    );
  } catch (error: unknown) {
    const failure = toApiLoadFailure(error);
    const blockedReason = runAgentForensicsBlockedReason(failure);

    throw new Error(blockedReason ?? formatExportSealedManifestAwareApiError(failure));
  }
}

/** Trace-derived redacted invocation forensics (TB-110). */
export async function getRunToolInvocationForensics(
  runId: string,
): Promise<RunToolInvocationForensicsPayload> {
  try {
    return await apiGetSealedManifestAware<RunToolInvocationForensicsPayload>(
      `/v1/architecture/review/${encodeRequiredPathSegment(runId, "runId")}/tool-invocation-forensics`,
    );
  } catch (error: unknown) {
    const failure = toApiLoadFailure(error);
    const blockedReason = runAgentForensicsBlockedReason(failure);

    throw new Error(blockedReason ?? formatExportSealedManifestAwareApiError(failure));
  }
}

/** On-demand structural evaluation of persisted `parsedResultJson` per trace (no OTel side effects in API). */
export async function getRunAgentEvaluation(
  runId: string,
): Promise<AgentOutputEvaluationSummaryPayload> {
  try {
    return await apiGetSealedManifestAware<AgentOutputEvaluationSummaryPayload>(
      `/v1/architecture/review/${encodeRequiredPathSegment(runId, "runId")}/agent-evaluation`,
    );
  } catch (error: unknown) {
    const failure = toApiLoadFailure(error);
    const blockedReason = runAgentForensicsBlockedReason(failure);

    throw new Error(blockedReason ?? formatExportSealedManifestAwareApiError(failure));
  }
}

/** Redaction-safe retrieval grounding diagnostics for one authority run. */
export async function getRunRetrievalGrounding(
  runId: string,
): Promise<RunRetrievalGroundingPayload> {
  try {
    return await apiGetSealedManifestAware<RunRetrievalGroundingPayload>(
      `/v1/authority/reviews/${encodeRequiredPathSegment(runId, "runId")}/retrieval-grounding`,
    );
  } catch (error: unknown) {
    const failure = toApiLoadFailure(error);
    const blockedReason = runRetrievalGroundingBlockedReason(failure);

    throw new Error(blockedReason ?? formatExportSealedManifestAwareApiError(failure));
  }
}

/** Latest authority manifest document JSON for a run (`GET /v1/authority/reviews/{runId}/signed-review-record`). */
export async function getAuthorityRunManifest(runId: string): Promise<unknown> {
  try {
    return await apiGetSealedManifestAware<unknown>(
      `/v1/authority/reviews/${encodeRequiredPathSegment(runId, "runId")}/signed-review-record`,
    );
  } catch (error: unknown) {
    const failure = toApiLoadFailure(error);
    const blockedReason = runManifestReadBlockedReason(failure);

    throw new Error(blockedReason ?? formatExportSealedManifestAwareApiError(failure));
  }
}

/** Unified decision rationale for operator triage (`GET /v1/runs/{runId}/review-trail/rationale`). */
export async function getRunRationale(
  runId: string,
  options?: ApiGetOptions,
): Promise<components["schemas"]["RunRationale"]> {
  try {
    return await apiGetSealedManifestAware<components["schemas"]["RunRationale"]>(
      `/v1/runs/${encodeRequiredPathSegment(runId, "runId")}/review-trail/rationale`,
      options,
    );
  } catch (error: unknown) {
    const failure = toApiLoadFailure(error);
    const blockedReason = runRationaleBlockedReason(failure);

    throw new Error(blockedReason ?? formatExportSealedManifestAwareApiError(failure));
  }
}

/** Aggregate sponsor explanation (themes, posture, counts) with nested full explanation payload. */
export async function getRunExplanationSummary(
  runId: string,
  options?: Pick<ApiGetOptions, "scopeHeaders" | "signal">,
): Promise<RunExplanationSummary> {
  const signal = options?.signal;
  signal?.throwIfAborted();

  try {
    const summary = await apiGetSealedManifestAware<RunExplanationSummary>(
      `/v1/explain/runs/${encodeRequiredPathSegment(runId, "runId")}/aggregate`,
      options,
    );
    signal?.throwIfAborted();
    return summary;
  } catch (error: unknown) {
    // The sealed-manifest helper formats request failures. Cancellation is not a failed read.
    signal?.throwIfAborted();
    const failure = toApiLoadFailure(error);
    const blockedReason = runExplanationSummaryBlockedReason(failure);

    throw new Error(blockedReason ?? formatExportSealedManifestAwareApiError(failure));
  }
}
