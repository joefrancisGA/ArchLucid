import {
  apiGet,
  applyCorrelationHeaders,
  ensureOidcBearerReady,
  resolveRequest,
  throwApiRequestError,
} from "@/lib/api/http";
import { parseOkJsonResponseOrThrow } from "@/lib/api/http-verbs-parse-ok-json";
import { BACKGROUND_JOB_STATE } from "@/lib/background-job-state";
import type { components } from "@/lib/openapi-schemas";

export type BackgroundJobInfo = components["schemas"]["BackgroundJobInfo"];
export type BackgroundJobState = NonNullable<BackgroundJobInfo["state"]>;

function encodeRequiredJobId(jobId: string): string {
  const normalized = jobId.trim();

  if (normalized.length === 0) {
    throw new Error("jobId is required.");
  }

  return encodeURIComponent(normalized);
}

export async function fetchBackgroundJob(jobId: string, signal?: AbortSignal): Promise<BackgroundJobInfo> {
  return apiGet<BackgroundJobInfo>(
    `/v1/jobs/${encodeRequiredJobId(jobId)}`,
    signal === undefined ? undefined : { signal },
  );
}

export async function fetchBackgroundJobResultJson<T>(jobId: string): Promise<T> {
  await ensureOidcBearerReady();
  const encodedJobId = encodeRequiredJobId(jobId);
  const { url, headers } = await resolveRequest(`/v1/jobs/${encodedJobId}/file`);
  const { headers: h, correlationId } = applyCorrelationHeaders(headers);

  const response = await fetch(url, { method: "GET", headers: h });
  const text = await response.text();

  if (!response.ok) {
    throwApiRequestError(response, text, correlationId);
  }

  return parseOkJsonResponseOrThrow<T>(response, text, correlationId);
}

export async function waitForBackgroundJobTerminal(
  jobId: string,
  options?: { readonly pollIntervalMs?: number; readonly timeoutMs?: number },
): Promise<BackgroundJobInfo> {
  const pollIntervalMs = options?.pollIntervalMs ?? 400;
  const timeoutMs = options?.timeoutMs ?? 30_000;
  const deadline = Date.now() + timeoutMs;
  const timeoutError = new Error(`Background job ${jobId} did not complete within ${timeoutMs}ms.`);
  const controller = new AbortController();
  let timer: ReturnType<typeof setTimeout> | undefined;
  const timeout = new Promise<never>((_, reject) => {
    timer = setTimeout(() => {
      controller.abort(timeoutError);
      reject(timeoutError);
    }, timeoutMs);
  });

  async function poll(): Promise<BackgroundJobInfo> {
    while (!controller.signal.aborted && Date.now() < deadline) {
      const info = await fetchBackgroundJob(jobId, controller.signal);
      const remainingMs = deadline - Date.now();

      if (controller.signal.aborted || remainingMs <= 0) break;

      if (
        info.state === BACKGROUND_JOB_STATE.Succeeded
        || info.state === BACKGROUND_JOB_STATE.Failed
        || info.state === BACKGROUND_JOB_STATE.Canceled
      ) {
        return info;
      }

      await new Promise((resolve) => {
        setTimeout(resolve, Math.min(pollIntervalMs, remainingMs));
      });
    }

    throw timeoutError;
  }

  // Bound the caller's wait even if setup or a status read does not observe abort promptly.
  try {
    return await Promise.race([poll(), timeout]);
  } finally {
    clearTimeout(timer);
  }
}
