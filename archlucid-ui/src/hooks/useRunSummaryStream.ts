"use client";

import { useEffect, useState } from "react";

import { isDocumentHidden } from "@/lib/document-visibility";
import {
  RUN_SUMMARY_FALLBACK_POLL_MS,
  shouldRunRunSummaryFallbackPoll,
  type RunSummaryStreamPhase,
} from "@/lib/runs/run-summary-stream-poll-policy";
import { getRunSummary } from "@/lib/api";
import { toApiLoadFailure } from "@/lib/api-load-failure";
import { runSummaryBlockedReason } from "@/lib/runs/run-summary-blocked-reason";
import type { RunSummary } from "@/types/authority";

export type { RunSummaryStreamPhase };

export type UseRunSummaryStreamResult = {
  summary: RunSummary | null;
  streamPhase: RunSummaryStreamPhase;
  sseConnected: boolean;
  streamBlockedReason: string | null;
};

/**
 * Live run summary updates via SSE (`GET /v1/authority/reviews/{id}/events` through `/api/proxy`), with HTTP polling fallback.
 */
export function useRunSummaryStream(
  runId: string | null,
  options: { enabled: boolean; initialSummary?: RunSummary | null; retryToken?: number },
): UseRunSummaryStreamResult {
  const initial = options.initialSummary ?? null;
  const retryToken = options.retryToken ?? 0;
  const [summary, setSummary] = useState<RunSummary | null>(initial);
  const [streamPhase, setStreamPhase] = useState<RunSummaryStreamPhase>("streaming");
  const [sseConnected, setSseConnected] = useState(false);
  const [streamBlockedReason, setStreamBlockedReason] = useState<string | null>(null);
  useEffect(() => {
    setSummary(initial);
  }, [initial]);

  useEffect(() => {
    if (!options.enabled || runId === null || runId.length === 0) {
      return;
    }

    let disposed = false;
    let phase: RunSummaryStreamPhase = "streaming";
    let interval: number | undefined;
    let fallbackRead: AbortController | undefined;
    let es: EventSource | null = null;
    setStreamPhase("streaming");
    setSseConnected(false);
    setStreamBlockedReason(null);

    const stopFallback = () => {
      if (interval !== undefined) {
        window.clearInterval(interval);
        interval = undefined;
      }

      fallbackRead?.abort();
      fallbackRead = undefined;
    };

    const isActive = () => !disposed && phase !== "complete";

    const canPoll = () => isActive() && shouldRunRunSummaryFallbackPoll({
      sseConnected: false, // Entering the streaming phase also stops the fallback.
      documentHidden: isDocumentHidden(),
      streamPhase: phase,
    });

    const complete = () => {
      phase = "complete";
      stopFallback();
      es?.close();
      setSseConnected(false);
      setStreamPhase("complete");
    };

    const tickFallback = async () => {
      if (!canPoll() || fallbackRead !== undefined) {
        return;
      }

      const read = new AbortController();
      fallbackRead = read;

      try {
        const next = await getRunSummary(runId, { signal: read.signal });

        if (read.signal.aborted || !canPoll()) {
          return;
        }

        // A body-less 2xx must not poison consumers with `undefined`; they contract on `null`.
        setSummary(next ?? null);
        if (next?.hasGoldenManifest === true) {
          complete();
        }
      } catch (error: unknown) {
        if (read.signal.aborted || !canPoll()) {
          return;
        }

        const cause = error instanceof Error ? error.cause ?? error : error;
        const blockedReason = runSummaryBlockedReason(toApiLoadFailure(cause));
        if (blockedReason !== null) {
          setStreamBlockedReason(blockedReason);
          complete();
        }
      } finally {
        // A cancelled read can settle after a later outage has started a different read.
        if (fallbackRead === read) {
          fallbackRead = undefined;
        }
      }
    };

    const ensureFallback = () => {
      if (interval !== undefined || !canPoll()) {
        return;
      }

      interval = window.setInterval(() => void tickFallback(), RUN_SUMMARY_FALLBACK_POLL_MS);
      void tickFallback();
    };

    const startFallback = () => {
      if (!isActive()) {
        return;
      }

      phase = "poll-fallback";
      setSseConnected(false);
      setStreamPhase(phase);
      ensureFallback();
    };

    const onVisibilityChange = () => {
      if (isDocumentHidden()) {
        stopFallback();
      } else {
        ensureFallback();
      }
    };

    document.addEventListener("visibilitychange", onVisibilityChange);

    const cleanup = () => {
      disposed = true;
      document.removeEventListener("visibilitychange", onVisibilityChange);
      stopFallback();
      es?.close();
    };

    const url = `${window.location.origin}/api/proxy/v1/authority/reviews/${encodeURIComponent(runId)}/events`;

    try {
      es = new EventSource(url);
    } catch {
      startFallback();
      return cleanup;
    }

    es.onopen = () => {
      if (!isActive()) {
        return;
      }

      phase = "streaming";
      stopFallback();
      setSseConnected(true);
      setStreamPhase(phase);
    };

    es.addEventListener("status", (ev: MessageEvent) => {
      if (!isActive() || typeof ev.data !== "string") {
        return;
      }

      try {
        setSummary(JSON.parse(ev.data) as RunSummary);
      } catch {
        /* ignore malformed chunk */
      }
    });

    es.addEventListener("complete", () => {
      if (isActive()) {
        complete();
      }
    });

    es.addEventListener("error", (event) => {
      // Server-sent "error" messages are followed by "complete". Only a native
      // transport error starts the fallback, and the browser owns reconnection.
      if (!(event instanceof MessageEvent)) {
        startFallback();
      }
    });

    return cleanup;
  }, [runId, options.enabled, retryToken]);

  return { summary, streamPhase, sseConnected, streamBlockedReason };
}
