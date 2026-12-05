"use client";
import { cn } from "@/lib/utils";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";

import dynamic from "next/dynamic";
import Link from "next/link";
import { useEffect, useMemo, useState } from "react";

import { GraphStaticFallback } from "@/components/GraphStaticFallback";
import { ArchitectureGraphTemporalSnapshotGuardCallout } from "@/components/graph/ArchitectureGraphTemporalSnapshotGuardCallout";
import { OperatorApiProblem } from "@/components/operator/OperatorApiProblem";
import {
  OperatorLoadingNotice,
  OperatorMalformedCallout,
  OperatorTryNext,
} from "@/components/operator/OperatorShellMessage";
import { CONTRADICTION_LIMIT, CONTRADICTION_STATUS } from "@/lib/findings/evidence-contradiction-review";
import type { ApiLoadFailureState } from "@/lib/api-load-failure";
import {
  loadArchitectureGraphViewModel,
  loadArchitectureGraphViewModelAtAsOf,
} from "@/lib/load-architecture-graph-view-model";
import { architectureGraphTemporalSnapshotBlockedReason } from "@/lib/graph/architecture-graph-temporal-snapshot-blocked-reason";
import type { GraphViewModel } from "@/types/graph";
import { Button } from "@/components/ui/button";

const GraphViewer = dynamic(
  () => import("@/components/GraphViewer").then((m) => m.GraphViewer),
  {
    ssr: false,
    loading: () => (
      <div
        role="status"
        aria-live="polite"
        aria-label="Loading interactive architecture graph"
        className="rounded-lg border border-neutral-200 dark:border-neutral-700"
      >
        <GraphStaticFallback />
      </div>
    ),
  },
);

export type ArchitectureGraphViewerProps = {
  runId: string;
  /** ISO-8601 UTC (or with offset) — this review’s created time; range slider maximum. */
  anchorRunCreatedUtc?: string;
  /** Earliest graph snapshot time in the project (from recent runs list). Range slider minimum. */
  graphHistoryMinCreatedUtc?: string;
  /** Disables the temporal scrubber (e.g. static demo reviews). */
  disableTemporalBrowsing?: boolean;
  /** Advisory readings attached to the authorized anchor review, never a historical snapshot. */
  contradictionAlternatives?: readonly string[];
};

/**
 * Read-only architecture graph preview for run detail: loads `GET /v1/evidence-graph/reviews/{runId}` and renders React Flow
 * with compact chrome (see {@link GraphViewer} `compactChrome`).
 */
export function ArchitectureGraphViewer(props: ArchitectureGraphViewerProps) {
  const [graph, setGraph] = useState<GraphViewModel | null>(null);
  const [loadedAnchorKey, setLoadedAnchorKey] = useState<string | null>(null);
  const [pagingNote, setPagingNote] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const [malformedMessage, setMalformedMessage] = useState<string | null>(null);
  const [failure, setFailure] = useState<ApiLoadFailureState | null>(null);
  const [asOfUserMs, setAsOfUserMs] = useState<number | null>(null);

  const minMs = useMemo(() => {
    if (
      props.disableTemporalBrowsing === true ||
      typeof props.graphHistoryMinCreatedUtc !== "string" ||
      props.graphHistoryMinCreatedUtc.trim().length === 0 ||
      typeof props.anchorRunCreatedUtc !== "string" ||
      props.anchorRunCreatedUtc.trim().length === 0
    ) {
      return 0;
    }

    const n = Date.parse(props.graphHistoryMinCreatedUtc.trim());

    return Number.isFinite(n) ? n : 0;
  }, [props.anchorRunCreatedUtc, props.disableTemporalBrowsing, props.graphHistoryMinCreatedUtc]);

  const maxMs = useMemo(() => {
    if (
      props.disableTemporalBrowsing === true ||
      typeof props.anchorRunCreatedUtc !== "string" ||
      props.anchorRunCreatedUtc.trim().length === 0
    ) {
      return 0;
    }

    const n = Date.parse(props.anchorRunCreatedUtc.trim());

    return Number.isFinite(n) ? n : 0;
  }, [props.anchorRunCreatedUtc, props.disableTemporalBrowsing]);

  const useTemporal =
    props.disableTemporalBrowsing !== true &&
    typeof props.graphHistoryMinCreatedUtc === "string" &&
    props.graphHistoryMinCreatedUtc.trim().length > 0 &&
    typeof props.anchorRunCreatedUtc === "string" &&
    props.anchorRunCreatedUtc.trim().length > 0 &&
    maxMs > 0;

  useEffect(() => {
    if (!useTemporal) {
      setAsOfUserMs(null);

      return;
    }

    setAsOfUserMs(maxMs);
  }, [useTemporal, maxMs, props.runId]);

  const effectiveAsOfMs = useMemo(() => {
    if (!useTemporal) {
      return null;
    }

    return asOfUserMs ?? maxMs;
  }, [useTemporal, asOfUserMs, maxMs]);
  // The anchor review's graph can be persisted after the review was created.
  // Only explicit backward browsing should resolve a graph by timestamp.
  const browsingHistory = effectiveAsOfMs !== null && effectiveAsOfMs < maxMs;

  useEffect(() => {
    let canceled = false;
    const rid = props.runId.trim();

    async function runLoad(): Promise<void> {
      setLoading(true);
      setGraph(null);
      setLoadedAnchorKey(null);
      setPagingNote(null);
      setMalformedMessage(null);
      setFailure(null);

      if (rid.length === 0) {
        if (!canceled) {
          setLoading(false);
        }

        return;
      }

      if (browsingHistory) {
        const safeMs = Math.min(Math.max(effectiveAsOfMs, minMs), maxMs);
        const asOfIso = new Date(safeMs).toISOString();
        const result = await loadArchitectureGraphViewModelAtAsOf(rid, asOfIso);

        if (canceled) {
          return;
        }

        if (!result.ok) {
          if (result.kind === "malformed") {
            setMalformedMessage(result.message);
          } else {
            setFailure(result.failure);
          }

          setLoading(false);

          return;
        }

        const combined =
          result.note !== null && result.note.trim().length > 0 ? result.note : null;

        setGraph(result.graph);
        setPagingNote(combined);
        setLoading(false);

        return;
      }

      const result = await loadArchitectureGraphViewModel(rid);

      if (canceled) {
        return;
      }

      if (!result.ok) {
        if (result.kind === "malformed") {
          setMalformedMessage(result.message);
        } else {
          setFailure(result.failure);
        }

        setLoading(false);

        return;
      }

      setGraph(result.graph);
      setLoadedAnchorKey(rid);
      setPagingNote(result.note);
      setLoading(false);
    }

    void runLoad();

    return () => {
      canceled = true;
    };
  }, [props.runId, browsingHistory, effectiveAsOfMs, minMs, maxMs]);

  if (loading) {
    return (
      <OperatorLoadingNotice>
        <strong>Loading architecture graph.</strong>
        <p className={cn("mt-2 text-neutral-700 dark:text-neutral-300", OPERATOR_TYPOGRAPHY.body)}>
          Fetching components and relationships for this review…
        </p>
      </OperatorLoadingNotice>
    );
  }

  if (malformedMessage !== null) {
    return (
      <OperatorMalformedCallout>
        <strong>Architecture graph response was not usable.</strong>
        <p className="mt-2">{malformedMessage}</p>
      </OperatorMalformedCallout>
    );
  }

  if (failure !== null) {
    const temporalBlockedReason =
      browsingHistory ? architectureGraphTemporalSnapshotBlockedReason(failure) : null;

    return (
      <>
        {temporalBlockedReason !== null ? (
          <ArchitectureGraphTemporalSnapshotGuardCallout failure={failure} />
        ) : (
          <OperatorApiProblem failure={failure} variant="warning" />
        )}
        <div className="mt-3">
          <OperatorTryNext>
            Confirm the review exists and you have access. You can still open the full{" "}
            <Link href={`/insights/evidence-graph?runId=${encodeURIComponent(props.runId.trim())}`} className="font-medium underline">
              graph explorer
            </Link>{" "}
            to try other graph modes (review trail, neighborhoods).
          </OperatorTryNext>
        </div>
      </>
    );
  }

  if (graph === null) {
    return null;
  }

  const explorerHref = `/insights/evidence-graph?runId=${encodeURIComponent(props.runId.trim())}`;
  const scrubValueMs = Math.min(Math.max(effectiveAsOfMs ?? maxMs, minMs), maxMs);
  const showScrubber = useTemporal && maxMs > minMs;

  return (
    <div className="space-y-3">
      {showScrubber ? (
        <div className="rounded-md border border-neutral-200 bg-neutral-50/80 p-3 dark:border-neutral-700 dark:bg-neutral-900/40">
          <label
            className={cn("block font-medium text-neutral-900 dark:text-neutral-100", OPERATOR_TYPOGRAPHY.body)}
            htmlFor="architecture-graph-as-of-range"
          >
            As-of instant (UTC)
          </label>
          <p className={cn("m-0 mt-1 text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}>
            Scrub backward to the latest committed graph snapshot at or before the selected time for this review&apos;s
            project. The right edge shows this review&apos;s saved graph.
          </p>
          <input
            id="architecture-graph-as-of-range"
            data-testid="architecture-graph-as-of-range"
            type="range"
            className="mt-3 w-full"
            aria-label="Select architecture graph as-of time in UTC"
            min={minMs}
            max={maxMs}
            value={scrubValueMs}
            onChange={(ev) => {
              setAsOfUserMs(Number(ev.target.value));
            }}
          />
          <p className={cn("m-0 mt-1 font-mono text-neutral-700 dark:text-neutral-300", OPERATOR_TYPOGRAPHY.helper)} aria-live="polite">
            {browsingHistory ? new Date(scrubValueMs).toISOString() : "This review’s saved graph"}
          </p>
        </div>
      ) : null}
      {pagingNote !== null ? (
        <p className={cn("rounded-md border border-amber-600/40 bg-al-surface-raised px-3 py-2 text-al-text-primary dark:border-amber-700/50 m-0 p-2", OPERATOR_TYPOGRAPHY.body)}>
          {pagingNote}
        </p>
      ) : null}
      {loadedAnchorKey === props.runId.trim() && !browsingHistory
        && props.contradictionAlternatives && props.contradictionAlternatives.length > 0 ? (
          <aside aria-label={CONTRADICTION_STATUS} className="rounded-md border border-al-border px-3 py-2">
            <p className={OPERATOR_TYPOGRAPHY.body}>{CONTRADICTION_STATUS}</p>
            <ul className="list-disc pl-4">
              {props.contradictionAlternatives.map((values) => <li key={values}>Recorded alternatives: {values}</li>)}
            </ul>
            <p className={OPERATOR_TYPOGRAPHY.helper}>{CONTRADICTION_LIMIT}</p>
          </aside>
        ) : null}
      <GraphViewer graph={graph} runId={props.runId.trim()} presentation="operator" compactChrome />
      <div className="flex flex-wrap items-center gap-3">
        <Button type="button" variant="outline" size="sm" asChild>
          <Link href={explorerHref}>Open full graph explorer</Link>
        </Button>
        <p className={cn("m-0 text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}>
          The explorer supports review-trail views, decision subgraphs, and architecture mode filters.
        </p>
      </div>
    </div>
  );
}
