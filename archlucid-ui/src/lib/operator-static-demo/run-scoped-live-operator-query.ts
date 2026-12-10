import { shouldSkipLiveAuthorityRunScopedApi } from "@/lib/operator-static-demo/run-scoped-live-api";

/** Curated demo slugs must not call live authority or pilot run-scoped HTTP surfaces. */
export function shouldDisableLiveRunScopedOperatorQuery(runId: string): boolean {
  const trimmed = runId.trim();

  if (trimmed.length === 0) {
    return false;
  }

  return shouldSkipLiveAuthorityRunScopedApi(trimmed);
}

export const SHOWCASE_PILOT_RUN_DELTAS_SKIPPED_MESSAGE =
  "Curated showcase reviews do not load live sponsor proof signals for this id.";