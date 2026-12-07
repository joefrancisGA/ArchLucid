"use client";

import { useRouter, useSearchParams } from "next/navigation";
import { useCallback, useEffect, useLayoutEffect, useMemo, useRef, useState } from "react";

import { useAskProjectRunsQuery } from "@/hooks/use-ask-project-runs-query";
import {
  fetchEvolutionCandidates,
  fetchEvolutionResults,
  postEvolutionSimulate,
} from "@/lib/api";
import type { ApiLoadFailureState } from "@/lib/api-load-failure";
import { toApiLoadFailure } from "@/lib/api-load-failure";
import { parseEvolutionPlanSnapshot } from "@/lib/evolution-plan-snapshot";
import {
  type ImpactPreviewBaselineOption,
  type ImpactPreviewComparisonScope,
} from "@/lib/impact-preview-page-types";
import {
  impactPreviewComparisonScopeHrefFromSearch,
  parseImpactPreviewComparisonScopeFromSearch,
} from "@/lib/impact-preview/impact-preview-comparison-scope-url";
import {
  impactPreviewBaselineHrefFromSearch,
  impactPreviewCandidateHrefFromSearch,
  parseImpactPreviewBaselineFromSearch,
  parseImpactPreviewCandidateIdFromSearch,
} from "@/lib/impact-preview/impact-preview-selection-url";
import {
  readFindingApplyChangePreviewQuery,
  recordFindingApplyChangePreviewCompleted,
} from "@/lib/findings/finding-apply-change-preview-gate";
import { runSummaryDisplayLabel } from "@/lib/runs/run-summary-display-label";
import {
  readImpactPreviewLastBaselinePair,
  writeImpactPreviewLastBaselinePair,
  type ImpactPreviewLastBaselinePair,
} from "@/lib/impact-preview/impact-preview-last-baseline-pair-storage";
import type { components } from "@/lib/openapi-schemas";
import type { EvolutionCandidateChangeSetResponse, EvolutionResultsResponse } from "@/types/evolution";

function asEvolutionCandidateRows(
  rows: components["schemas"]["EvolutionCandidateChangeSetResponse"][],
): EvolutionCandidateChangeSetResponse[] {
  return rows as EvolutionCandidateChangeSetResponse[];
}

import { IMPACT_PREVIEW_PATH } from "@/lib/impact-preview-route";

import type { EvolutionReviewPageViewModel } from "./evolution-review-view-model";
import type { EvolutionReviewPageServerLoad } from "./load-evolution-review-page-data";

export type UseEvolutionReviewPageOptions = {
  readonly basePathname?: string;
};

function mergeBaselineOptions(
  linkedRunIds: readonly string[],
  finalizedRuns: ReadonlyArray<{ readonly runId: string; readonly label: string }>,
): ImpactPreviewBaselineOption[] {
  const byId = new Map<string, ImpactPreviewBaselineOption>();

  for (const run of finalizedRuns) {
    byId.set(run.runId, { runId: run.runId, label: run.label });
  }

  for (const runId of linkedRunIds) {
    if (!byId.has(runId)) {
      byId.set(runId, { runId, label: runId });
    }
  }

  return Array.from(byId.values());
}

export function useEvolutionReviewPage(
  serverLoad: EvolutionReviewPageServerLoad,
  scopedRunId: string,
  options?: UseEvolutionReviewPageOptions,
): EvolutionReviewPageViewModel {
  const router = useRouter();
  const searchParams = useSearchParams();
  const isDemo = serverLoad.mode === "demo";
  const basePathname = options?.basePathname?.trim() ?? IMPACT_PREVIEW_PATH;

  const rawComparisonScope = searchParams.get("scope");
  const urlComparisonScope = useMemo(
    () => parseImpactPreviewComparisonScopeFromSearch(rawComparisonScope),
    [rawComparisonScope],
  );
  const urlCandidateId = parseImpactPreviewCandidateIdFromSearch(searchParams.get("candidateId"));
  const urlBaselineId = parseImpactPreviewBaselineFromSearch(searchParams.get("baseline"));

  const [candidates, setCandidates] = useState<EvolutionCandidateChangeSetResponse[]>(
    serverLoad.mode === "live" ? serverLoad.candidates : [],
  );
  const [selectedId, setSelectedId] = useState<string | null>(
    serverLoad.mode === "live" ? serverLoad.selectedId : null,
  );
  const [selectedBaselineId, setSelectedBaselineId] = useState<string | null>(urlBaselineId);
  const [comparisonScope, setComparisonScope] = useState<ImpactPreviewComparisonScope>(urlComparisonScope);
  const [detailOutcome, setDetailOutcome] = useState<{
    candidateId: string | null;
    detail: EvolutionResultsResponse | null;
    failure: ApiLoadFailureState | null;
    loading: boolean;
  } | null>(() => serverLoad.mode === "live" ? {
    candidateId: serverLoad.selectedId,
    detail: serverLoad.detail,
    failure: serverLoad.detailFailure,
    loading: false,
  } : null);
  const detailSelection = useRef<{ candidateId: string | null; version: number }>({
    candidateId: selectedId,
    version: 0,
  });
  const hasSelection = selectedId !== null && selectedId !== "";
  const activeDetail =
    hasSelection && detailOutcome?.candidateId === selectedId ? detailOutcome : null;
  const detail = activeDetail?.detail ?? null;
  const detailFailure = activeDetail?.failure ?? null;
  const detailLoading = !isDemo && Boolean(selectedId) && (activeDetail?.loading ?? true);
  const [listLoading, setListLoading] = useState(false);
  const [simulateBusy, setSimulateBusy] = useState(false);
  const [listFailure, setListFailure] = useState<ApiLoadFailureState | null>(
    serverLoad.mode === "live" ? serverLoad.listFailure : null,
  );
  const [simulateFailure, setSimulateFailure] = useState<ApiLoadFailureState | null>(null);
  const [lastRefreshedAt, setLastRefreshedAt] = useState<Date | null>(
    serverLoad.mode === "live" && serverLoad.listFailure === null ? new Date() : null,
  );
  const [continueLastPair, setContinueLastPair] = useState<ImpactPreviewLastBaselinePair | null>(null);

  useEffect(() => {
    setContinueLastPair(readImpactPreviewLastBaselinePair());
  }, []);

  useEffect(() => {
    setComparisonScope(urlComparisonScope);
  }, [urlComparisonScope]);

  useEffect(() => {
    if (urlCandidateId === null) {
      return;
    }

    setSelectedId(urlCandidateId);
  }, [urlCandidateId]);

  useEffect(() => {
    setSelectedBaselineId(urlBaselineId);
  }, [urlBaselineId]);

  const selectCandidate = useCallback(
    (candidateId: string) => {
      setSelectedId(candidateId);
      router.replace(
        impactPreviewCandidateHrefFromSearch(searchParams.toString(), candidateId, basePathname),
        { scroll: false },
      );
    },
    [basePathname, router, searchParams],
  );

  const selectBaseline = useCallback(
    (baselineId: string) => {
      setSelectedBaselineId(baselineId);
      router.replace(
        impactPreviewBaselineHrefFromSearch(searchParams.toString(), baselineId, basePathname),
        { scroll: false },
      );
    },
    [basePathname, router, searchParams],
  );

  const rememberBaselinePair = useCallback((baselineRunId: string | null, candidateRunId: string | null) => {
    if (baselineRunId === null || candidateRunId === null) {
      return;
    }

    const trimmedBaseline = baselineRunId.trim();
    const trimmedCandidate = candidateRunId.trim();

    if (trimmedBaseline.length === 0 || trimmedCandidate.length === 0) {
      return;
    }

    const pair: ImpactPreviewLastBaselinePair = {
      baselineRunId: trimmedBaseline,
      candidateRunId: trimmedCandidate,
    };
    writeImpactPreviewLastBaselinePair(pair);
    setContinueLastPair(pair);
  }, []);

  const resumeContinueLastPair = useCallback((pair: ImpactPreviewLastBaselinePair) => {
    setSelectedBaselineId(pair.baselineRunId);
    setSelectedId(pair.candidateRunId);
    writeImpactPreviewLastBaselinePair(pair);
    setContinueLastPair(pair);

    let nextHref = impactPreviewCandidateHrefFromSearch(
      searchParams.toString(),
      pair.candidateRunId,
      basePathname,
    );
    nextHref = impactPreviewBaselineHrefFromSearch(
      nextHref.includes("?") ? nextHref.split("?")[1] ?? "" : "",
      pair.baselineRunId,
      basePathname,
    );

    router.replace(nextHref, { scroll: false });
  }, [basePathname, router, searchParams]);

  const skipInitialClientListFetchRef = useRef(serverLoad.mode === "live");
  const skipInitialDetailFetchRef = useRef(
    serverLoad.mode === "live" &&
      serverLoad.selectedId !== null &&
      serverLoad.selectedId !== "" &&
      (serverLoad.detail !== null || serverLoad.detailFailure !== null),
  );

  const runsQuery = useAskProjectRunsQuery("default", {
    forCompare: true,
    committedOnly: true,
    enabled: !isDemo,
  });

  const baselineRunOptions = useMemo((): ReadonlyArray<{ readonly runId: string; readonly label: string }> => {
    const seededBaselineId = readFindingApplyChangePreviewQuery(
      new URLSearchParams(typeof window === "undefined" ? "" : window.location.search),
    ).baselineRunId;

    if (isDemo || runsQuery.data === undefined) {
      return seededBaselineId !== null ? [{ runId: seededBaselineId, label: seededBaselineId }] : [];
    }

    const fromRuns = runsQuery.data.items.map((item) => ({
      runId: item.runId,
      label: runSummaryDisplayLabel(item),
    }));

    if (seededBaselineId !== null && !fromRuns.some((item) => item.runId === seededBaselineId)) {
      return [...fromRuns, { runId: seededBaselineId, label: seededBaselineId }];
    }

    return fromRuns;
  }, [isDemo, runsQuery.data]);

  const loadList = useCallback(async () => {
    setListLoading(true);
    setListFailure(null);

    try {
      const body = await fetchEvolutionCandidates(100);
      const rows = asEvolutionCandidateRows(body.candidates ?? []);

      setCandidates(rows);
      setSelectedId((prev) => {
        if (prev !== null && rows.some((c) => c.candidateChangeSetId === prev)) {
          return prev;
        }

        return rows.length > 0 ? (rows[0]?.candidateChangeSetId ?? null) : null;
      });
      setLastRefreshedAt(new Date());
    } catch (e) {
      setListFailure(toApiLoadFailure(e));
      setCandidates([]);
      setSelectedId(null);
    } finally {
      setListLoading(false);
    }
  }, []);

  useLayoutEffect(() => {
    const request = detailSelection.current;
    request.candidateId = selectedId;
    return () => {
      request.candidateId = null;
      request.version += 1;
    };
  }, [selectedId]);

  const loadDetail = useCallback(async (candidateId: string) => {
    // A completed simulation may request a refresh after its candidate is no longer selected.
    if (detailSelection.current.candidateId !== candidateId) return;

    const version = ++detailSelection.current.version;
    setDetailOutcome((previous) => ({
      candidateId,
      detail: previous?.candidateId === candidateId ? previous.detail : null,
      failure: null,
      loading: true,
    }));

    try {
      const res = await fetchEvolutionResults(candidateId);
      if (detailSelection.current.version === version) {
        setDetailOutcome({ candidateId, detail: res, failure: null, loading: false });
      }
    } catch (e) {
      if (detailSelection.current.version === version) {
        setDetailOutcome({ candidateId, detail: null, failure: toApiLoadFailure(e), loading: false });
      }
    }
  }, []);

  useEffect(() => {
    if (isDemo) {
      return;
    }

    if (skipInitialClientListFetchRef.current) {
      skipInitialClientListFetchRef.current = false;

      return;
    }

    void loadList();
  }, [isDemo, loadList]);

  useEffect(() => {
    if (isDemo) {
      return;
    }

    if (selectedId === null || selectedId === "") {
      return;
    }

    if (skipInitialDetailFetchRef.current) {
      skipInitialDetailFetchRef.current = false;

      return;
    }

    void loadDetail(selectedId);
  }, [isDemo, selectedId, loadDetail]);

  const planSnapshot = useMemo(() => {
    if (detail === null) {
      return null;
    }

    return parseEvolutionPlanSnapshot(detail.planSnapshotJson);
  }, [detail]);

  const baselineOptions = useMemo(
    () => mergeBaselineOptions(planSnapshot?.linkedArchitectureRunIds ?? [], baselineRunOptions),
    [baselineRunOptions, planSnapshot?.linkedArchitectureRunIds],
  );

  useEffect(() => {
    if (baselineOptions.length === 0) {
      setSelectedBaselineId(null);

      return;
    }

    const trimmedScopedRunId = scopedRunId.trim();

    setSelectedBaselineId((prev) => {
      if (urlBaselineId !== null && baselineOptions.some((option) => option.runId === urlBaselineId)) {
        return urlBaselineId;
      }

      if (
        trimmedScopedRunId.length > 0 &&
        baselineOptions.some((option) => option.runId === trimmedScopedRunId)
      ) {
        return trimmedScopedRunId;
      }

      if (prev !== null && baselineOptions.some((option) => option.runId === prev)) {
        return prev;
      }

      const seeded = readFindingApplyChangePreviewQuery(
        new URLSearchParams(typeof window === "undefined" ? "" : window.location.search),
      ).baselineRunId;

      if (seeded !== null && baselineOptions.some((option) => option.runId === seeded)) {
        return seeded;
      }

      return null;
    });
  }, [baselineOptions, scopedRunId, urlBaselineId]);

  const toggleComparisonScope = useCallback((key: keyof ImpactPreviewComparisonScope) => {
    setComparisonScope((prev) => {
      const next = { ...prev, [key]: !prev[key] };

      router.replace(
        impactPreviewComparisonScopeHrefFromSearch(searchParams.toString(), next, basePathname),
        { scroll: false },
      );

      return next;
    });
  }, [basePathname, router, searchParams]);

  const retryDetailLoad = useCallback(async () => {
    if (selectedId === null || selectedId === "") {
      return;
    }

    await loadDetail(selectedId);
  }, [loadDetail, selectedId]);

  const onSimulate = useCallback(async () => {
    if (selectedId === null || selectedId === "") {
      return;
    }

    setSimulateBusy(true);
    setSimulateFailure(null);

    try {
      await postEvolutionSimulate(selectedId);
      const previewQuery = readFindingApplyChangePreviewQuery(
        new URLSearchParams(typeof window === "undefined" ? "" : window.location.search),
      );
      const baselineRunId = selectedBaselineId ?? previewQuery.baselineRunId;

      if (baselineRunId !== null && previewQuery.findingId !== null) {
        recordFindingApplyChangePreviewCompleted(baselineRunId, previewQuery.findingId);
      }

      rememberBaselinePair(selectedBaselineId, selectedId);
      await loadDetail(selectedId);
      await loadList();
    } catch (e) {
      setSimulateFailure(toApiLoadFailure(e));
    } finally {
      setSimulateBusy(false);
    }
  }, [selectedId, selectedBaselineId, loadDetail, loadList, rememberBaselinePair]);

  return {
    isDemo,
    candidates,
    selectedId,
    setSelectedId,
    selectCandidate,
    selectedBaselineId,
    setSelectedBaselineId,
    selectBaseline,
    baselineOptions,
    comparisonScope,
    toggleComparisonScope,
    detail,
    listLoading,
    detailLoading,
    simulateBusy,
    listFailure,
    detailFailure,
    simulateFailure,
    loadList,
    loadDetail: retryDetailLoad,
    onSimulate,
    planSnapshot,
    lastRefreshedAt,
    continueLastPair,
    resumeContinueLastPair,
    rememberBaselinePair,
  };
}
