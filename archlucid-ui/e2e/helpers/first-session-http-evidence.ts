/** Never attach a Playwright API response or thrown request error to the test reporter. */
export type FirstSessionHttpStage =
  | "sign-in-session"
  | "capture-upload"
  | "security-report"
  | "review-graph"
  | "review-publication"
  | "review-readiness"
  | "review-finalize"
  | "review-export"
  | "review-export-eligibility";

export async function firstSessionHttp<T>(stage: FirstSessionHttpStage, request: () => Promise<T>): Promise<T> {
  try {
    return await request();
  } catch {
    // APIRequestContext errors may include Authorization, Cookie, and CSRF headers.
    throw new Error(`First-session ${stage}: request-failed`);
  }
}

export function hasFirstSessionProblem(body: string, reason: "evidence-conflict" | "unsealed-export"): boolean {
  return reason === "evidence-conflict"
    ? /recorded evidence conflicts remain unresolved/i.test(body)
    : /export requires a finalized review/i.test(body);
}

export function classifyFirstSessionGraphNotFound(body: string): string {
  if (/does not have a graph snapshot/i.test(body)) {
    return "graph-snapshot-unavailable";
  }
  return /(?:run|review) '[^']+' was not found/i.test(body) ? "review-not-found" : "graph-404-unclassified";
}

const reviewStates = new Set([
  "Created", "TasksGenerated", "WaitingForResults", "Retrying", "ReadyForCommit",
  "Committed", "Failed", "FailedPartial", "ExecutionCompletedQualityRejected", "PartiallyCompleted",
]);

export function firstSessionPublicationReceipt(value: unknown) {
  const run = (value as { run?: Record<string, unknown> } | null)?.run;
  return {
    status: typeof run?.legacyRunStatus === "string" && reviewStates.has(run.legacyRunStatus)
      ? run.legacyRunStatus : "unknown",
    hasGraphSnapshot: run?.hasGraphSnapshot === true,
    hasFindingsSnapshot: run?.hasFindingsSnapshot === true,
    hasGoldenManifest: run?.hasGoldenManifest === true,
    isDeadLettered: run?.isDeadLettered === true,
  };
}
