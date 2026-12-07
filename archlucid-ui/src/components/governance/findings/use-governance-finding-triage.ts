"use client";

import { useCallback, useMemo, useState } from "react";

import type { GovernanceFindingQueueRow } from "@/app/(operator)/governance/findings/governance-finding-queue-row";
import { governanceQueueRowFindingIdEquals } from "@/lib/governance/governance-findings-queue-selection";

export type GovernanceFindingTriageState = {
  readonly open: boolean;
  readonly activeIndex: number;
  readonly activeRow: GovernanceFindingQueueRow | null;
  readonly findingRows: readonly GovernanceFindingQueueRow[];
  readonly canGoPrevious: boolean;
  readonly canGoNext: boolean;
  readonly openAtIndex: (index: number) => void;
  readonly openForRow: (row: GovernanceFindingQueueRow) => void;
  readonly close: () => void;
  readonly goPrevious: () => void;
  readonly goNext: () => void;
  readonly setOpen: (open: boolean) => void;
};

/** Stay-in-list triage keeps finding identity stable across changes to displayed order. */
export function useGovernanceFindingTriage(
  displayedRows: readonly GovernanceFindingQueueRow[],
): GovernanceFindingTriageState {
  const findingRows = useMemo(
    () => displayedRows.filter((row) => row.recordKind === "finding"),
    [displayedRows],
  );
  const [open, setOpen] = useState(false);
  const [selection, setSelection] = useState<Pick<GovernanceFindingQueueRow, "runId" | "findingId"> | null>(null);

  const findRowIndex = useCallback(
    (row: Pick<GovernanceFindingQueueRow, "runId" | "findingId">) =>
      findingRows.findIndex(
        (candidate) =>
          candidate.runId.trim() === row.runId.trim()
          && governanceQueueRowFindingIdEquals(candidate.findingId, row.findingId),
      ),
    [findingRows],
  );
  const activeIndex = selection === null ? -1 : findRowIndex(selection);
  const activeRow = findingRows[activeIndex] ?? null;
  const canGoPrevious = activeIndex > 0;
  const canGoNext = activeIndex >= 0 && activeIndex < findingRows.length - 1;

  const selectIndex = useCallback((index: number) => {
    const row = findingRows[index];
    if (row !== undefined) {
      setSelection({ runId: row.runId, findingId: row.findingId });
    }
  }, [findingRows]);

  const openAtIndex = useCallback((index: number) => {
    if (index >= 0 && index < findingRows.length) {
      selectIndex(index);
      setOpen(true);
    }
  }, [findingRows.length, selectIndex]);

  const openForRow = useCallback((row: GovernanceFindingQueueRow) => {
    openAtIndex(findRowIndex(row));
  }, [findRowIndex, openAtIndex]);

  const close = useCallback(() => setOpen(false), []);

  const goPrevious = useCallback(() => {
    if (canGoPrevious) {
      selectIndex(activeIndex - 1);
    }
  }, [activeIndex, canGoPrevious, selectIndex]);

  const goNext = useCallback(() => {
    if (canGoNext) {
      selectIndex(activeIndex + 1);
    }
  }, [activeIndex, canGoNext, selectIndex]);

  return {
    open,
    activeIndex,
    activeRow,
    findingRows,
    canGoPrevious,
    canGoNext,
    openAtIndex,
    openForRow,
    close,
    goPrevious,
    goNext,
    setOpen,
  };
}
