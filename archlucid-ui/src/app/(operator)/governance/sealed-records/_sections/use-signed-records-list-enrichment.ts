"use client";

import { useCallback, useRef, useState, type Dispatch, type RefObject, type SetStateAction } from "react";

import { enrichSignedRecordsListRows } from "./enrich-signed-records-list-rows";
import type { SignedRecordsListRow } from "./signed-records-list-row";

export function useSignedRecordsListEnrichment(options: {
  readonly rows: readonly SignedRecordsListRow[];
  readonly setRows: Dispatch<SetStateAction<readonly SignedRecordsListRow[]>>;
  readonly mountedRef: RefObject<boolean>;
}) {
  const { rows, setRows, mountedRef } = options;
  const [enriching, setEnriching] = useState(false);
  const [enrichmentFailed, setEnrichmentFailed] = useState(false);
  const [retryingRunId, setRetryingRunId] = useState<string | null>(null);
  const [retryFailedRunId, setRetryFailedRunId] = useState<string | null>(null);
  const [retrySucceededRunId, setRetrySucceededRunId] = useState<string | null>(null);
  const retryRequestsRef = useRef<Map<string, symbol>>(new Map());
  const activeRetryRef = useRef<symbol | null>(null);

  const enrichRows = useCallback(
    async (baseRows: readonly SignedRecordsListRow[], canApplyState: () => boolean) => {
      setEnrichmentFailed(false);
      setEnriching(true);

      try {
        const enrichedRows = await enrichSignedRecordsListRows(baseRows);

        if (!canApplyState()) {
          return;
        }

        setRows(enrichedRows);
      } catch {
        if (!canApplyState()) {
          return;
        }

        setEnrichmentFailed(true);
      } finally {
        if (!canApplyState()) {
          return;
        }

        setEnriching(false);
      }
    },
    [setRows],
  );

  const resetRetryState = useCallback(() => {
    // A replacement list request owns any subsequent row state.
    retryRequestsRef.current.clear();
    activeRetryRef.current = null;
    setRetryingRunId(null);
    setRetryFailedRunId(null);
    setRetrySucceededRunId(null);
  }, []);

  const retryRow = useCallback(
    async (runId: string) => {
      const existingRow = rows.find((row) => row.runId === runId);

      if (existingRow === undefined) {
        return;
      }

      const request = Symbol();
      retryRequestsRef.current.set(runId, request);
      activeRetryRef.current = request;

      const canApplyRow = () => mountedRef.current && retryRequestsRef.current.get(runId) === request;
      const ownsStatus = () => activeRetryRef.current === request;

      setRetryingRunId(runId);
      setRetryFailedRunId(null);
      setRetrySucceededRunId(null);

      try {
        const [enrichedRow] = await enrichSignedRecordsListRows([existingRow]);

        if (!canApplyRow()) {
          return;
        }

        setRows((currentRows) => currentRows.map((row) => (row.runId === runId ? enrichedRow : row)));

        if (ownsStatus()) {
          if (enrichedRow.recordLookupFailure !== null || enrichedRow.signedRecordHref === null) {
            setRetryFailedRunId(runId);
          } else {
            setRetrySucceededRunId(runId);
          }
        }
      } catch {
        if (canApplyRow() && ownsStatus()) {
          setRetryFailedRunId(runId);
        }
      } finally {
        if (canApplyRow()) {
          retryRequestsRef.current.delete(runId);

          if (ownsStatus()) {
            activeRetryRef.current = null;
            setRetryingRunId(null);
          }
        }
      }
    },
    [mountedRef, rows, setRows],
  );

  return {
    enriching,
    enrichmentFailed,
    retryingRunId,
    retryFailedRunId,
    retrySucceededRunId,
    enrichRows,
    resetRetryState,
    retryRow,
  };
}
