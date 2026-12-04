"use client";

import { useCallback, useEffect, useRef, useState } from "react";

import { askArchLucidStream } from "@/lib/api/ask-sse-stream";
import type { AskResponse } from "@/types/conversation";

const TOKEN_FLUSH_MS = 20;

export type AskStreamRequest = {
  threadId?: string;
  runId?: string;
  question: string;
  baseRunId?: string;
  targetRunId?: string;
};

export type UseAskStreamResult = {
  tokens: string;
  isStreaming: boolean;
  error: string | null;
  ask: (
    request: AskStreamRequest,
    signal?: AbortSignal,
  ) => Promise<{ response: AskResponse | null; error: string | null }>;
  reset: () => void;
};

/** Consumes `POST /v1/ask/stream` SSE tokens with a short flush window to limit re-renders (TB-178). */
export function useAskStream(): UseAskStreamResult {
  const [tokens, setTokens] = useState("");
  const [isStreaming, setIsStreaming] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const streamVersionRef = useRef(0);
  const pendingRef = useRef("");
  const flushTimerRef = useRef<number | undefined>(undefined);

  const flushPending = useCallback(() => {
    if (pendingRef.current.length === 0) {
      return;
    }

    const chunk = pendingRef.current;
    pendingRef.current = "";
    setTokens((previous) => previous + chunk);
  }, []);

  const scheduleFlush = useCallback(() => {
    if (flushTimerRef.current !== undefined) {
      return;
    }

    flushTimerRef.current = window.setTimeout(() => {
      flushTimerRef.current = undefined;
      flushPending();
    }, TOKEN_FLUSH_MS);
  }, [flushPending]);

  const clearFlushTimer = useCallback(() => {
    if (flushTimerRef.current !== undefined) {
      window.clearTimeout(flushTimerRef.current);
      flushTimerRef.current = undefined;
    }
  }, []);

  const retireStream = useCallback(() => {
    streamVersionRef.current += 1;
    clearFlushTimer();
    pendingRef.current = "";
  }, [clearFlushTimer]);

  useEffect(() => retireStream, [retireStream]);

  const reset = useCallback(() => {
    retireStream();
    setTokens("");
    setIsStreaming(false);
    setError(null);
  }, [retireStream]);

  const ask = useCallback(
    async (
      request: AskStreamRequest,
      signal?: AbortSignal,
    ): Promise<{ response: AskResponse | null; error: string | null }> => {
      retireStream();
      const version = streamVersionRef.current;
      const ownsView = () => streamVersionRef.current === version;
      setTokens("");
      setError(null);
      setIsStreaming(true);

      let streamError: string | null = null;

      const response = await askArchLucidStream(
        request,
        {
          onToken: (text) => {
            if (!ownsView()) return;
            pendingRef.current += text;
            scheduleFlush();
          },
          onDone: () => {
            if (ownsView()) flushPending();
          },
          onError: (detail) => {
            streamError = detail;
            if (!ownsView()) return;
            clearFlushTimer();
            pendingRef.current = "";
            setError(detail);
          },
        },
        signal,
      ).finally(() => {
        if (!ownsView()) return;
        clearFlushTimer();
        flushPending();
        setIsStreaming(false);
      });

      return { response, error: streamError };
    },
    [clearFlushTimer, flushPending, retireStream, scheduleFlush],
  );

  return { tokens, isStreaming, error, ask, reset };
}
