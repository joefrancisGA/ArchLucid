import { encodeRequiredPathSegment } from "@/lib/api/api-boundary-normalization";
import { proxyJsonGet } from "@/lib/proxy-json-client";

import { parseAssessmentCorrectionStatusView } from "./parse-assessment-correction-status";
import type { AssessmentCorrectionStatusView } from "./assessment-correction-status-types";

const SHA256_PATTERN = /^[0-9a-fA-F]{64}$/;
const GUID_PATTERN =
  /^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$/;

export function isAssessmentCorrectionDescriptorSha256(value: string): boolean {
  return SHA256_PATTERN.test(value.trim());
}

export function isAssessmentCorrectionGuid(value: string): boolean {
  return GUID_PATTERN.test(value.trim());
}

export type FetchAssessmentCorrectionStatusRequest = {
  readonly originalAssessmentId: string;
  readonly originalDescriptorSha256: string;
  readonly coverageComplete?: boolean;
  readonly signal?: AbortSignal;
};

export async function fetchAssessmentCorrectionStatus(
  request: FetchAssessmentCorrectionStatusRequest,
): Promise<AssessmentCorrectionStatusView> {
  const assessmentId = encodeRequiredPathSegment(request.originalAssessmentId, "originalAssessmentId");
  const descriptor = request.originalDescriptorSha256.trim().toLowerCase();

  if (!isAssessmentCorrectionDescriptorSha256(descriptor)) {
    throw new Error("originalDescriptorSha256 must be a 64-character SHA-256 digest.");
  }

  const coverage = request.coverageComplete === false ? "false" : "true";
  const path =
    `/api/proxy/v1/operator/assessment-corrections/${assessmentId}?originalDescriptorSha256=${encodeURIComponent(descriptor)}&coverageComplete=${coverage}`;

  const raw = await proxyJsonGet<unknown>(path, {
    signal: request.signal,
    cache: "no-store",
  });
  const parsed = parseAssessmentCorrectionStatusView(raw);

  if (parsed === null) {
    throw new Error("Assessment correction status response was not recognized.");
  }

  return parsed;
}