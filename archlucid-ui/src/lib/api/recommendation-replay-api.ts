import type { LearningProfile } from "@/types/recommendation-learning";
import type { ReplayResponse } from "@/types/authority";
import { formatExportSealedManifestAwareApiError } from "@/lib/api/export-sealed-manifest-conflict";
import { recommendationLearningMutationBlockedReason } from "@/lib/internal/recommendation-learning-mutation-blocked-reason";
import { reviewReplayMutationBlockedReason } from "@/lib/runs/review-replay-mutation-blocked-reason";
import { isReplayValidationModeId } from "@/lib/replay-validation-workflow";
import { toApiLoadFailure } from "@/lib/api-load-failure";
import { applyCorrelationHeaders, ensureOidcBearerReady, resolveRequest, throwApiRequestError } from "./http";
import { parseOkJsonResponseOrThrow } from "./http-verbs-parse-ok-json";
import { isRecord, trimRequiredPathSegment } from "./api-boundary-normalization";

function parseLearningProfile(response: Response, text: string, correlationId: string): LearningProfile {
  const parsed: unknown = parseOkJsonResponseOrThrow<unknown>(response, text, correlationId);

  if (!isRecord(parsed) || typeof parsed.generatedUtc !== "string") {
    throw new Error("Learning profile response was not recognized.");
  }

  return parsed as LearningProfile;
}

function parseReplayResponse(response: Response, text: string, correlationId: string): ReplayResponse {
  const parsed: unknown = parseOkJsonResponseOrThrow<unknown>(response, text, correlationId);

  if (!isRecord(parsed)) {
    throw new Error("Replay response was not recognized.");
  }

  return parsed as ReplayResponse;
}

export async function rebuildLearningProfile(): Promise<LearningProfile> {
  try {
    await ensureOidcBearerReady();
    const { url, headers } = await resolveRequest("/v1/recommendation-learning/rebuild");
    const { headers: h, correlationId } = applyCorrelationHeaders(headers);
    h.set("Content-Type", "application/json");
    const response = await fetch(url, {
      method: "POST",
      headers: h,
      cache: "no-store",
    });
    const text = await response.text();

    if (!response.ok) {
      throwApiRequestError(response, text, correlationId);
    }

    return parseLearningProfile(response, text, correlationId);
  } catch (error: unknown) {
    const failure = toApiLoadFailure(error);
    const blockedReason = recommendationLearningMutationBlockedReason(failure);

    throw new Error(blockedReason ?? formatExportSealedManifestAwareApiError(failure));
  }
}

/** Replays an authority chain for a run using the specified mode (ReconstructOnly, RebuildManifest, RebuildArtifacts). */
export async function replayRun(runId: string, mode: string): Promise<ReplayResponse> {
  const normalizedRunId = trimRequiredPathSegment(runId, "runId");
  const normalizedMode = mode.trim();

  if (!isReplayValidationModeId(normalizedMode)) {
    throw new Error("Replay mode was not recognized.");
  }

  try {
    await ensureOidcBearerReady();
    const { url, headers } = await resolveRequest("/v1/authority/replay");
    const { headers: h, correlationId } = applyCorrelationHeaders(headers);
    h.set("Content-Type", "application/json");
    const response = await fetch(url, {
      method: "POST",
      headers: h,
      cache: "no-store",
      body: JSON.stringify({ runId: normalizedRunId, mode: normalizedMode }),
    });
    const text = await response.text();

    if (!response.ok) {
      throwApiRequestError(response, text, correlationId);
    }

    return parseReplayResponse(response, text, correlationId);
  } catch (error: unknown) {
    const failure = toApiLoadFailure(error);
    const blockedReason = reviewReplayMutationBlockedReason(failure);

    throw new Error(blockedReason ?? formatExportSealedManifestAwareApiError(failure));
  }
}