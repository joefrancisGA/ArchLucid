"use client";

import { useRouter, type ReadonlyURLSearchParams } from "next/navigation";
import { useCallback, useEffect, useRef } from "react";

import type { GovernanceFindingQueueRow } from "@/app/(operator)/governance/findings/governance-finding-queue-row";
import { useGovernanceFindingTriage } from "@/components/governance/findings/use-governance-finding-triage";
import { governanceQueueRowFindingIdEquals } from "@/lib/governance/governance-findings-queue-selection";
import {
  GOVERNANCE_FINDING_TRIAGE_FOCUSED_FINDING_PARAM,
  governanceFindingTriagePanelsHrefFromSearch,
  parseGovernanceFindingTriageFocusedFindingIdFromSearch,
} from "@/lib/governance/governance-finding-triage-panels-url";
import { useFindingsQueuePath } from "@/lib/product-line/use-findings-queue-path";

/** Triage panel state with durable `focusedFinding` URL cursor for Working-mode queue navigation. */
export function useGovernanceFindingTriageWithCursor(
  displayedRows: readonly GovernanceFindingQueueRow[],
  searchParams: ReadonlyURLSearchParams,
) {
  const router = useRouter();
  const pathname = useFindingsQueuePath();
  const rawCursor = searchParams.get(GOVERNANCE_FINDING_TRIAGE_FOCUSED_FINDING_PARAM);
  const urlFindingId = parseGovernanceFindingTriageFocusedFindingIdFromSearch(rawCursor);
  const triage = useGovernanceFindingTriage(displayedRows);
  const { activeIndex, activeRow, findingRows, open, close: closeLocal, openAtIndex: openLocalAtIndex } = triage;
  const handledCursor = useRef<{ raw: string | null } | null>(null);

  const syncCursorToUrl = useCallback((findingId: string | null) => {
    if (findingId === null ? rawCursor === null : governanceQueueRowFindingIdEquals(findingId, urlFindingId)) {
      return;
    }

    router.replace(
      governanceFindingTriagePanelsHrefFromSearch(searchParams.toString(), findingId, pathname),
      { scroll: false },
    );
  }, [pathname, rawCursor, router, searchParams, urlFindingId]);

  useEffect(() => {
    // Only a new URL selection may override locally navigated drawer state.
    if (handledCursor.current?.raw !== rawCursor) {
      if (urlFindingId.length > 0 && findingRows.length === 0) {
        return;
      }

      handledCursor.current = { raw: rawCursor };
      const index = urlFindingId.length > 0
        ? findingRows.findIndex((row) => governanceQueueRowFindingIdEquals(row.findingId, urlFindingId))
        : -1;

      if (index >= 0) {
        openLocalAtIndex(index);
      } else {
        closeLocal();
        syncCursorToUrl(null);
      }

      return;
    }

    if (open && activeRow === null && findingRows.length > 0) {
      closeLocal();
      syncCursorToUrl(null);
    }
  }, [activeRow, closeLocal, findingRows, open, openLocalAtIndex, rawCursor, syncCursorToUrl, urlFindingId]);

  const openAtIndex = useCallback((index: number) => {
    const row = findingRows[index];
    if (row !== undefined) {
      openLocalAtIndex(index);
      syncCursorToUrl(row.findingId);
    }
  }, [findingRows, openLocalAtIndex, syncCursorToUrl]);

  const openForRow = useCallback((row: GovernanceFindingQueueRow) => {
    const index = findingRows.findIndex(
      (candidate) =>
        candidate.runId.trim() === row.runId.trim()
        && governanceQueueRowFindingIdEquals(candidate.findingId, row.findingId),
    );
    openAtIndex(index);
  }, [findingRows, openAtIndex]);

  const close = useCallback(() => {
    closeLocal();
    syncCursorToUrl(null);
  }, [closeLocal, syncCursorToUrl]);

  return {
    ...triage,
    openAtIndex,
    openForRow,
    close,
    goPrevious: () => { if (triage.canGoPrevious) openAtIndex(activeIndex - 1); },
    goNext: () => { if (triage.canGoNext) openAtIndex(activeIndex + 1); },
    setOpen: (next: boolean) => {
      if (next) openAtIndex(Math.max(0, activeIndex));
      else close();
    },
  };
}
