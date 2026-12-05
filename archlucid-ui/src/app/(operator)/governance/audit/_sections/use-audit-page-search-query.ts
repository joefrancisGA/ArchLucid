"use client";

import { useQueryClient } from "@tanstack/react-query";
import { useCallback, useEffect, useRef, useState } from "react";
import { useRouter, useSearchParams } from "next/navigation";

import type { ApiLoadFailureState } from "@/lib/api-load-failure";
import { toApiLoadFailure } from "@/lib/api-load-failure";
import type { AuditEvent, CursorPagedResponse } from "@/lib/api";
import { useWorkspaceActiveRun } from "@/components/WorkspaceActiveRunContext";
import { operatorQueryKeys } from "@/lib/query/operator-query-keys";
import { OPERATOR_QUERY_GC_MS } from "@/lib/query/operator-query-stale-time";
import { useOperatorScopeQueryKey } from "@/hooks/use-operator-scope-query-key";
import { getDemoSampleAuditTrailEvents } from "@/lib/demo-audit-sample-events";
import { GOVERNANCE_AUDIT_PATH } from "@/lib/governance/governance-route-paths";
import {
  auditTrailCursorHrefFromSearch,
  parseAuditTrailCursorFromSearch,
} from "@/lib/governance/audit-trail-cursor-url";

import type { AuditFilterFields } from "./audit-page-helpers";
import { resolveAuditScopedRunId, shouldDeferAuditAutoSearch } from "./audit-page-helpers";
import { resolveAuditSearchPageForUi, shouldInjectAuditDemoOnSearchError } from "./resolve-audit-search-page-for-ui";
import {
  auditFiltersToQueryRecord,
  fetchAuditEventsSearch,
} from "./audit-events-query-fetch";

type UseAuditPageSearchQueryOptions = {
  readonly runId: string;
  readonly currentFilters: () => AuditFilterFields;
  readonly setFailure: (failure: ApiLoadFailureState | null) => void;
  readonly pathname: string;
  readonly searchParams: ReturnType<typeof useSearchParams>;
  readonly router: ReturnType<typeof useRouter>;
};

export function useAuditPageSearchQuery(options: UseAuditPageSearchQueryOptions) {
  const { runId, currentFilters, setFailure, pathname, searchParams, router } = options;

  const queryClient = useQueryClient();
  const scope = useOperatorScopeQueryKey();
  const workspaceRun = useWorkspaceActiveRun();
  const urlCursor = parseAuditTrailCursorFromSearch(searchParams.get("cursor"));
  const pendingUrlCursorRef = useRef(urlCursor);
  // A cursor belongs to the result set that produced it, not the editable filter form.
  const appliedSearchFiltersRef = useRef<AuditFilterFields | null>(null);

  const [events, setEvents] = useState<AuditEvent[]>([]);
  const [hasMoreResults, setHasMoreResults] = useState(false);
  const [auditNextCursor, setAuditNextCursor] = useState<string | null>(null);
  const [searching, setSearching] = useState(false);
  const [loadingMore, setLoadingMore] = useState(false);
  const [lastRefreshedAt, setLastRefreshedAt] = useState<Date | null>(null);

  const searchGenerationRef = useRef(0);
  const firstPageInFlightRef = useRef(false);
  const activeScopeKey = JSON.stringify(scope);
  const scopeKeyRef = useRef(activeScopeKey);
  scopeKeyRef.current = activeScopeKey;

  const initialAutoSearchPrimedRef = useRef(false);
  const lastAutoSearchUrlRunIdRef = useRef<string | null>(null);

  useEffect(() => {
    appliedSearchFiltersRef.current = null;
    setEvents([]);
    setHasMoreResults(false);
    setAuditNextCursor(null);
    setSearching(false);
    setLoadingMore(false);
    setLastRefreshedAt(null);

    return () => {
      searchGenerationRef.current += 1;
      firstPageInFlightRef.current = false;
      initialAutoSearchPrimedRef.current = false;
    };
  }, [activeScopeKey]);

  const syncCursorToUrl = useCallback(
    (nextCursor: string) => {
      const nextHref = auditTrailCursorHrefFromSearch(searchParams.toString(), nextCursor, pathname);

      if (`${window.location.pathname}${window.location.search}` !== nextHref) {
        router.replace(nextHref, { scroll: false });
      }
    },
    [pathname, router, searchParams],
  );

  const clearCursorFromUrl = useCallback(() => {
    syncCursorToUrl("");
  }, [syncCursorToUrl]);

  const executeSearch = useCallback(
    async (filters: AuditFilterFields, loadMoreCursor?: string | null) => {
      setFailure(null);

      return queryClient.fetchQuery({
        queryKey: operatorQueryKeys.auditEventsSearch(
          scope,
          auditFiltersToQueryRecord(filters),
          loadMoreCursor ?? null,
        ),
        queryFn: () => fetchAuditEventsSearch(filters, loadMoreCursor),
        staleTime: 0,
        gcTime: OPERATOR_QUERY_GC_MS,
      });
    },
    [queryClient, scope, setFailure],
  );

  const applySearchPageToState = useCallback(
    (page: CursorPagedResponse<AuditEvent>, filters: AuditFilterFields, options?: { readonly append?: boolean; readonly cursorUrlAlreadyCleared?: boolean }) => {
      const slice = resolveAuditSearchPageForUi(page, filters, { continuation: options?.append });

      if (options?.append === true) {
        setEvents((prev) => {
          const seen = new Set(prev.map((e) => e.eventId));
          const merged = [...prev];

          for (const ev of slice.events) {
            if (!seen.has(ev.eventId)) {
              merged.push(ev);
            }
          }

          return merged;
        });
      } else {
        appliedSearchFiltersRef.current = { ...filters };
        setLoadingMore(false);
        setEvents(slice.events);
        if (options?.cursorUrlAlreadyCleared === true) {
          pendingUrlCursorRef.current = "";
        } else {
          clearCursorFromUrl();
        }
      }

      setHasMoreResults(slice.hasMoreResults);
      setAuditNextCursor(slice.auditNextCursor);
      setLastRefreshedAt(new Date());
    },
    [clearCursorFromUrl],
  );

  const applyDemoAuditFallback = useCallback(() => {
    appliedSearchFiltersRef.current = null;
    setLoadingMore(false);
    setEvents(getDemoSampleAuditTrailEvents());
    setHasMoreResults(false);
    setAuditNextCursor(null);
    setFailure(null);
    setLastRefreshedAt(new Date());
  }, [setFailure]);

  const runSearchForFilters = useCallback(async (
    filters: AuditFilterFields,
    options?: { readonly cursorUrlAlreadyCleared?: boolean },
  ) => {
    const generation = ++searchGenerationRef.current;
    const isCurrent = () => searchGenerationRef.current === generation && scopeKeyRef.current === activeScopeKey;
    firstPageInFlightRef.current = true;
    setSearching(true);
    setLoadingMore(false);
    pendingUrlCursorRef.current = "";

    try {
      const page = await executeSearch(filters);

      if (isCurrent()) {
        applySearchPageToState(page, filters, options);
      }
    } catch (e) {
      if (!isCurrent()) {
        return;
      }

      if (shouldInjectAuditDemoOnSearchError(filters)) {
        applyDemoAuditFallback();
      } else {
        setFailure(toApiLoadFailure(e));
      }
    } finally {
      if (isCurrent()) {
        firstPageInFlightRef.current = false;
        setSearching(false);
      }
    }
  }, [activeScopeKey, applyDemoAuditFallback, applySearchPageToState, executeSearch, setFailure]);

  const runSearch = useCallback(() => runSearchForFilters(currentFilters()), [currentFilters, runSearchForFilters]);

  useEffect(() => {
    const urlRunIdParam = searchParams.get("runId")?.trim() ?? "";
    const scopedRunId = resolveAuditScopedRunId({
      urlRunId: urlRunIdParam,
      pathname: pathname ?? GOVERNANCE_AUDIT_PATH,
      search: searchParams.toString(),
      workspaceActiveRunId: workspaceRun?.activeRunId ?? null,
    });

    if (shouldDeferAuditAutoSearch(runId, scopedRunId)) {
      return;
    }

    const shouldAutoSearch =
      !initialAutoSearchPrimedRef.current || urlRunIdParam !== lastAutoSearchUrlRunIdRef.current;

    if (!shouldAutoSearch) {
      return;
    }

    initialAutoSearchPrimedRef.current = true;
    lastAutoSearchUrlRunIdRef.current = urlRunIdParam;
    void runSearch();
  }, [activeScopeKey, pathname, runId, runSearch, searchParams, workspaceRun?.activeRunId]);

  const loadMore = useCallback(async () => {
    const filters = appliedSearchFiltersRef.current;

    if (firstPageInFlightRef.current || !auditNextCursor || !filters) {
      return;
    }

    const generation = searchGenerationRef.current;
    const canApply = () => appliedSearchFiltersRef.current === filters
      && searchGenerationRef.current === generation && scopeKeyRef.current === activeScopeKey;
    setLoadingMore(true);
    setFailure(null);

    try {
      const page = await executeSearch(filters, auditNextCursor);

      if (!canApply()) {
        return;
      }

      setHasMoreResults(page.hasMore);
      setAuditNextCursor(page.nextCursor ?? null);
      syncCursorToUrl(page.nextCursor ?? "");

      setEvents((prev) => {
        const seen = new Set(prev.map((e) => e.eventId));
        const merged = [...prev];

        for (const ev of page.items) {
          if (!seen.has(ev.eventId)) {
            merged.push(ev);
          }
        }

        return merged;
      });
    } catch (e) {
      if (canApply()) {
        setFailure(toApiLoadFailure(e));
      }
    } finally {
      if (canApply()) {
        setLoadingMore(false);
      }
    }
  }, [activeScopeKey, auditNextCursor, executeSearch, setFailure, syncCursorToUrl]);

  const restoreUrlCursorPage = useCallback(async () => {
    const cursor = pendingUrlCursorRef.current.trim();
    const filters = appliedSearchFiltersRef.current;

    if (firstPageInFlightRef.current || cursor.length === 0 || !filters) {
      return;
    }

    const generation = searchGenerationRef.current;
    const canApply = () => appliedSearchFiltersRef.current === filters
      && searchGenerationRef.current === generation && scopeKeyRef.current === activeScopeKey;
    setLoadingMore(true);
    setFailure(null);

    try {
      const page = await executeSearch(filters, cursor);

      if (canApply()) {
        applySearchPageToState(page, filters, { append: true });
        pendingUrlCursorRef.current = "";
      }
    } catch (e) {
      if (canApply()) {
        setFailure(toApiLoadFailure(e));
      }
    } finally {
      if (canApply()) {
        setLoadingMore(false);
      }
    }
  }, [activeScopeKey, applySearchPageToState, executeSearch, setFailure]);

  useEffect(() => {
    pendingUrlCursorRef.current = parseAuditTrailCursorFromSearch(searchParams.get("cursor"));
  }, [searchParams]);

  useEffect(() => {
    if (searching || events.length === 0) {
      return;
    }

    if (pendingUrlCursorRef.current.trim().length === 0) {
      return;
    }

    void restoreUrlCursorPage();
  }, [events.length, restoreUrlCursorPage, searching]);

  return {
    events,
    hasMoreResults,
    searching,
    loadingMore,
    lastRefreshedAt,
    runSearch,
    runSearchForFilters,
    loadMore,
  };
}

export type AuditPageSearchQueryState = ReturnType<typeof useAuditPageSearchQuery>;
