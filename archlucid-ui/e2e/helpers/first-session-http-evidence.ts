/** Never attach a Playwright API response or thrown request error to the test reporter. */
export type FirstSessionHttpStage =
  | "sign-in-session"
  | "capture-upload"
  | "security-report"
  | "review-graph"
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
