"use client";

import { createContext, useContext, useEffect, useRef, useState } from "react";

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

type RunSummaryStreamOptions = { enabled: boolean; initialSummary?: RunSummary | null; retryToken?: number };
type RunSummaryStreamTransport = UseRunSummaryStreamResult & { liveSummary: RunSummary | null | undefined };

async function probeSealedManifestBlock(runId: string, signal?: AbortSignal): Promise<string | null> {
  try {
    await getRunSummary(runId, { signal });
    return null;
  } catch (error: unknown) {
    const cause = error instanceof Error ? error.cause ?? error : error;
    return runSummaryBlockedReason(toApiLoadFailure(cause));
  }
}

export const RunSummaryStreamContext = createContext<{
  runId: string;
  transport: RunSummaryStreamTransport;
  retry: () => void;
} | null>(null);

/** Reuse the review workspace's stream for the same run, or own one on standalone surfaces. */
export function useRunSummaryStream(
  runId: string | null,
  options: RunSummaryStreamOptions,
): UseRunSummaryStreamResult {
  const context = useContext(RunSummaryStreamContext);
  const shared = context?.runId === runId ? context : null;
  const local = useRunSummaryStreamTransport(runId, {
    ...options,
    enabled: options.enabled && shared === null,
  });
  const retryToken = options.retryToken ?? 0;
  const lastRetryToken = useRef(retryToken);
  const retryShared = shared?.retry;

  useEffect(() => {
    const changed = lastRetryToken.current !== retryToken;
    lastRetryToken.current = retryToken;

    if (changed && options.enabled) {
      retryShared?.();
    }
  }, [options.enabled, retryShared, retryToken]);

  const { streamPhase, sseConnected, streamBlockedReason, liveSummary } = shared?.transport ?? local;
  const summary = liveSummary === undefined ? (options.initialSummary ?? null) : liveSummary;
  return { summary, streamPhase, sseConnected, streamBlockedReason };
}

/** Owns SSE via the scoped proxy and a single visible-tab HTTP fallback. */
export function useRunSummaryStreamTransport(
  runId: string | null,
  options: RunSummaryStreamOptions,
): RunSummaryStreamTransport {
  const initial = options.initialSummary ?? null;
  const retryToken = options.retryToken ?? 0;
  const [latest, setLatest] = useState<{ runId: string; summary: RunSummary | null } | null>(null);
  const [streamPhase, setStreamPhase] = useState<RunSummaryStreamPhase>("streaming");
  const [sseConnected, setSseConnected] = useState(false);
  const [streamBlockedReason, setStreamBlockedReason] = useState<string | null>(null);

  useEffect(() => {
    setLatest(null);
  }, [runId]);

  useEffect(() => {
    if (!options.enabled || runId === null || runId.length === 0) {
      return;
    }

    let disposed = false;
    let phase: RunSummaryStreamPhase = "streaming";
    let sseOpened = false;
    let interval: number | undefined;
    let connectingWatchdog: number | undefined;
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
      // Keep the helper call self-consistent by deriving connection state from the phase.
      // Entering the streaming phase also stops the fallback.
      sseConnected: phase === "streaming",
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
        setLatest({ runId, summary: next ?? null });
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

    const clearConnectingWatchdog = () => {
      if (connectingWatchdog !== undefined) {
        window.clearTimeout(connectingWatchdog);
        connectingWatchdog = undefined;
      }
    };

    const startFallback = () => {
      if (!isActive()) {
        return;
      }

      clearConnectingWatchdog();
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
      clearConnectingWatchdog();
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

    // EventSource may neither open nor error. Until onopen, use HTTP fallback.
    connectingWatchdog = window.setTimeout(() => {
      connectingWatchdog = undefined;

      if (!sseOpened && isActive()) {
        startFallback();
      }
    }, 0);

    es.onopen = () => {
      if (!isActive()) {
        return;
      }

      sseOpened = true;
      clearConnectingWatchdog();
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
        setLatest({ runId, summary: JSON.parse(ev.data) as RunSummary });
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
        void probeSealedManifestBlock(runId).then((reason) => {
          if (!isActive()) {
            return;
          }

          if (reason !== null) {
            setStreamBlockedReason(reason);
            complete();
            return;
          }

          startFallback();
        });
      }
    });

    return cleanup;
  }, [runId, options.enabled, retryToken]);

  const liveSummary = latest?.runId === runId ? latest.summary : undefined;
  const summary = liveSummary === undefined ? initial : liveSummary;
  return { summary, streamPhase, sseConnected, streamBlockedReason, liveSummary };
}
