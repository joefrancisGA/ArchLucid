"use client";

import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { usePathname, useRouter, useSearchParams } from "next/navigation";

import { apiGet } from "@/lib/api";
import type { ApiLoadFailureState } from "@/lib/api-load-failure";
import { toApiLoadFailure } from "@/lib/api-load-failure";
import {
  parseSearchReviewEvidenceConfidenceFromSearch,
} from "@/lib/insights/search-review-evidence-confidence-url";
import {
  parseSearchReviewEvidenceQueryFromSearch,
  searchReviewEvidenceQueryHrefFromSearch,
} from "@/lib/insights/search-review-evidence-query-url";
import { SEARCH_REVIEW_EVIDENCE_PATH } from "@/lib/search-review-evidence-route";

import { recordSearchRecentQuery, readSearchRecentQueries, clearSearchRecentQueries } from "@/lib/search-recent-queries";
import type { RetrievalHit } from "./retrieval-hit";
import {
  retrievalHitRelevanceTier,
} from "./retrieval-hit-display";
import { SearchPageView } from "./SearchPageView";
import type { SearchPageViewModel } from "./search-page-view-model";

type SearchPageClientProps = {
  readonly buyerShell: boolean;
  readonly isDemo: boolean;
  readonly basePathname?: string;
  readonly pinnedArchitectureId?: string;
};

type SearchRequestState = {
  readonly runId: string;
  readonly results: RetrievalHit[];
  readonly hasSearched: boolean;
  readonly loading: boolean;
  readonly failure: ApiLoadFailureState | null;
};

export function SearchPageClient(props: SearchPageClientProps) {
  const buyerShell = props.buyerShell;
  const isDemo = props.isDemo;
  const basePathname = props.basePathname?.trim() ?? SEARCH_REVIEW_EVIDENCE_PATH;
  const pinnedArchitectureId = props.pinnedArchitectureId?.trim() ?? "";
  const router = useRouter();
  const pathname = usePathname() ?? basePathname;
  const searchParams = useSearchParams();
  const scopedRunId = (searchParams.get("runId") ?? "").trim();
  const urlQuery = parseSearchReviewEvidenceQueryFromSearch(searchParams.get("q"));
  const urlConfidence = parseSearchReviewEvidenceConfidenceFromSearch(searchParams.get("confidence"));

  const [query, setQueryState] = useState(urlQuery);
  const [requestState, setRequestState] = useState<SearchRequestState | null>(null);
  const [recentQueries, setRecentQueries] = useState<readonly string[]>(() => readSearchRecentQueries());
  const requestId = useRef(0);
  const lastSearchedQuery = useRef<string | null>(null);
  const hasMountedForRunScope = useRef(false);

  // Do not render the previous review's state while the URL scope changes.
  const currentRequest = requestState?.runId === scopedRunId ? requestState : null;

  // When the URL run scope changes, invalidate any in-flight work/state associated with the previous scope.
  // Avoid relying on cleanup-only effects (can be noisy under React 18 StrictMode dev behavior).
  useEffect(() => {
    if (!hasMountedForRunScope.current) {
      hasMountedForRunScope.current = true;
      return;
    }

    requestId.current += 1;
    lastSearchedQuery.current = null;
  }, [scopedRunId]);

  // Teardown-only cleanup (unmount).
  useEffect(() => {
    return () => {
      requestId.current += 1;
      lastSearchedQuery.current = null;
    };
  }, []);

  useEffect(() => {
    setQueryState(urlQuery);
  }, [urlQuery]);

  useEffect(() => {
    const handle = window.setTimeout(() => {
      const nextHref = searchReviewEvidenceQueryHrefFromSearch(searchParams.toString(), query, pathname);

      if (`${window.location.pathname}${window.location.search}` !== nextHref) {
        router.replace(nextHref, { scroll: false });
      }
    }, 250);

    return () => {
      window.clearTimeout(handle);
    };
  }, [pathname, query, router, searchParams]);

  const setRunId = useCallback(
    (next: string) => {
      const trimmed = next.trim();

      if (trimmed.length === 0) {
        return;
      }

      const params = new URLSearchParams(searchParams.toString());
      params.set("runId", trimmed);
      router.replace(`${basePathname}?${params.toString()}`, { scroll: false });
    },
    [basePathname, router, searchParams],
  );

  const search = useCallback(async (q: string) => {
    const id = ++requestId.current;
    lastSearchedQuery.current = q;
    setRequestState({ runId: scopedRunId, results: [], hasSearched: false, loading: true, failure: null });

    try {
      const params = new URLSearchParams();
      params.set("q", q);

      if (scopedRunId.length > 0) {
        params.set("runId", scopedRunId);
      }

      const results = await apiGet<RetrievalHit[]>(`/v1/retrieval/search?${params.toString()}`);

      if (id !== requestId.current) {
        return;
      }

      setRequestState({ runId: scopedRunId, results, hasSearched: true, loading: false, failure: null });
      setRecentQueries(recordSearchRecentQuery(q));
    } catch (e: unknown) {
      if (id === requestId.current) {
        setRequestState({
          runId: scopedRunId, results: [], hasSearched: true, loading: false, failure: toApiLoadFailure(e),
        });
      }
    }
  }, [scopedRunId]);

  const onSearch = useCallback(async (overrideQuery?: string) => {
    const q = (overrideQuery ?? query).trim();

    if (q.length === 0) {
      return;
    }

    if (overrideQuery !== undefined) {
      setQueryState(q);
    }

    await search(q);
  }, [query, search]);

  useEffect(() => {
    const q = urlQuery.trim();

    if (scopedRunId.length === 0 || q.length === 0 || lastSearchedQuery.current === q) {
      return;
    }

    void search(q);
  }, [search, scopedRunId, urlQuery]);

  const setQuery = useCallback((next: string): void => {
    setQueryState(next);
  }, []);

  const filteredResults = useMemo(() => {
    const results = currentRequest?.results ?? [];

    if (urlConfidence === null) {
      return results;
    }

    return results.filter((hit) => retrievalHitRelevanceTier(hit.score) === urlConfidence);
  }, [currentRequest, urlConfidence]);

  const model: SearchPageViewModel = {
    buyerShell,
    confidence: urlConfidence,
    failure: currentRequest?.failure ?? null,
    hasSearched: currentRequest?.hasSearched ?? false,
    isDemo,
    loading: currentRequest?.loading ?? false,
    onSearch,
    query,
    recentQueries,
    onClearRecentQueries: () => {
      clearSearchRecentQueries();
      setRecentQueries([]);
    },
    results: filteredResults,
    runId: scopedRunId,
    setQuery,
    setRunId,
    totalResultCount: currentRequest?.results.length ?? 0,
    basePathname,
    pinnedArchitectureId: pinnedArchitectureId.length > 0 ? pinnedArchitectureId : null,
  };

  return <SearchPageView model={model} />;
}
