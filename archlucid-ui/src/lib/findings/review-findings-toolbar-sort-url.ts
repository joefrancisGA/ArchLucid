import type { RunDetailFindingsSortKind } from "@/components/findings/run-detail-findings-toolbar-presentation";
import { buildOperatorHrefFromSearch } from "@/lib/operator/operator-url-href-from-search";

export const REVIEW_FINDINGS_TOOLBAR_SORT_PARAM = "findingsSort";

const SORT_IDS = new Set<string>(["trust-then-severity", "severity-desc", "severity-asc", "title-asc"]);

export const DEFAULT_REVIEW_FINDINGS_TOOLBAR_SORT: RunDetailFindingsSortKind = "trust-then-severity";

export function parseReviewFindingsToolbarSortFromSearch(
  raw: string | null | undefined,
): RunDetailFindingsSortKind {
  if (raw === null || raw === undefined) {
    return DEFAULT_REVIEW_FINDINGS_TOOLBAR_SORT;
  }

  const trimmed = raw.trim();

  if (!SORT_IDS.has(trimmed)) {
    return DEFAULT_REVIEW_FINDINGS_TOOLBAR_SORT;
  }

  return trimmed as RunDetailFindingsSortKind;
}

export function reviewFindingsToolbarSortHrefFromSearch(
  currentSearch: string,
  pathname: string,
  sort: RunDetailFindingsSortKind,
): string {
  return buildOperatorHrefFromSearch(currentSearch, pathname, {
    selectionSwitch: { kind: "disclosure-only" },
    mutate: (params) => {

    if (sort === DEFAULT_REVIEW_FINDINGS_TOOLBAR_SORT) {
      params.delete(REVIEW_FINDINGS_TOOLBAR_SORT_PARAM);
    } else {
      params.set(REVIEW_FINDINGS_TOOLBAR_SORT_PARAM, sort);
    }
    },
  });
}

/** Persists toolbar sort in the address bar without a Next.js soft navigation. */
export function writeReviewFindingsToolbarSortToUrl(sort: RunDetailFindingsSortKind): void {
  if (typeof window === "undefined") {
    return;
  }

  const url = new URL(window.location.href);

  if (sort === DEFAULT_REVIEW_FINDINGS_TOOLBAR_SORT) {
    url.searchParams.delete(REVIEW_FINDINGS_TOOLBAR_SORT_PARAM);
  } else {
    url.searchParams.set(REVIEW_FINDINGS_TOOLBAR_SORT_PARAM, sort);
  }

  window.history.replaceState(null, "", url.toString());
}
