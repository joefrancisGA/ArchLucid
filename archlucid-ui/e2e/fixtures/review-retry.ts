import { randomUUID } from "node:crypto";
import type { ServerResponse } from "node:http";

import type { RunDetail, RunSummary } from "@/types/authority";

const retryRunPattern = /^e2ec0f01-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/;
const failedAt = "2025-06-01T12:01:00.000Z";
export const RETRY_REVIEW_NAME = "Recovery fixture architecture";
export const RETRY_REVIEW_FAILURE = "The analysis service temporarily failed.";

export function newRetryFixtureRunId(): string {
  return `e2ec0f01${randomUUID().slice(8)}`;
}

/** Only the loopback mock uses these reserved UUIDs. Each test attempt has independent state. */
export function createReviewRetryFixture(original: RunDetail["run"]) {
  const reviews = new Map<string, { acceptedAt: string; polls: number; completedAt?: string }>();

  return (
    method: string | undefined,
    path: string,
    response: ServerResponse,
    sendJson: (response: ServerResponse, status: number, body: unknown) => void,
  ): boolean => {
    const execute = /^\/v1\/architecture\/review\/([^/]+)\/execute\/async$/.exec(path);
    const operation = /^\/v1\/operations\/run:([^/]+)$/.exec(path);
    const read = /^\/v1\/authority\/reviews\/([^/]+)(?:\/(buyer-summary|summary|critical-page-bundle))?$/.exec(path);
    const runId = (execute ?? operation ?? read)?.[1];
    if (!runId || !retryRunPattern.test(runId)) {
      return false;
    }

    const attempt = reviews.get(runId);
    const operationId = `run:${runId}`;
    if (execute && method === "POST") {
      if (attempt !== undefined) {
        sendJson(response, 409, { detail: "This fixture already accepted a retry." });
        return true;
      }
      reviews.set(runId, { acceptedAt: new Date().toISOString(), polls: 0 });
      response.writeHead(202, { Location: `/v1/operations/${operationId}` });
      response.end();
      return true;
    }

    if (method !== "GET" || (!operation && !read)) {
      return false;
    }

    if (operation) {
      if (attempt !== undefined && ++attempt.polls >= 4) {
        attempt.completedAt ??= new Date().toISOString();
      }
      // The prior attempt can still be projected immediately after 202. It must not
      // be announced as failure of this attempt, and 202 itself is not completion.
      const state = attempt?.completedAt ? "Succeeded" : (attempt?.polls ?? 0) < 2 ? "Failed" : "Running";
      sendJson(response, 200, {
        operationId,
        state,
        heartbeatUtc: state === "Failed" ? failedAt : attempt?.completedAt ?? attempt?.acceptedAt,
        stepLabel: state === "Succeeded" ? "Analysis complete" : state === "Running" ? "Analyzing evidence" : "Analysis failed",
        resultRef: { runId },
      });
      return true;
    }

    const completedAt = attempt?.completedAt;
    const failed = !completedAt;
    const phase = failed ? "Failed" : "Complete";
    const detail: RunDetail = {
      authorityLifecyclePhase: phase,
      run: {
        runId,
        architectureRequestId: original.architectureRequestId,
        projectId: original.projectId,
        createdUtc: original.createdUtc,
        displayName: RETRY_REVIEW_NAME,
        description: RETRY_REVIEW_NAME,
        structuralExecutionMode: original.structuralExecutionMode,
        legacyRunStatus: failed ? "Failed" : "ReadyForCommit",
        lastFailureReason: failed ? RETRY_REVIEW_FAILURE : null,
        retryCount: completedAt ? 1 : 0,
        completedUtc: completedAt,
        hasFindingsSnapshot: Boolean(completedAt),
      },
    };
    const summary: RunSummary = {
      runId,
      projectId: original.projectId,
      createdUtc: original.createdUtc,
      description: RETRY_REVIEW_NAME,
      authorityLifecyclePhase: phase,
      legacyRunStatus: detail.run.legacyRunStatus,
      hasFindingsSnapshot: detail.run.hasFindingsSnapshot,
      completedUtc: completedAt,
      retryCount: detail.run.retryCount,
    };
    const body = read?.[2] === "critical-page-bundle"
      ? { buyerSummary: detail, progressSummary: summary, manifestSummary: null, artifacts: [] }
      : read?.[2] === "summary" ? summary : detail;
    sendJson(response, 200, body);
    return true;
  };
}
