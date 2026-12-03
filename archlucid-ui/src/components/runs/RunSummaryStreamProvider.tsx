"use client";

import { useCallback, useState, type ReactNode } from "react";

import { RunSummaryStreamContext, useRunSummaryStreamTransport } from "@/hooks/useRunSummaryStream";

/** A review workspace owns one transport for its findings refresh and progress tracker. */
export function RunSummaryStreamProvider({
  runId, enabled, children,
}: {
  readonly runId: string;
  readonly enabled: boolean;
  readonly children: ReactNode;
}) {
  const [retryToken, setRetryToken] = useState(0);
  const retry = useCallback(() => setRetryToken((value) => value + 1), []);
  const transport = useRunSummaryStreamTransport(runId, { enabled, retryToken });

  return (
    <RunSummaryStreamContext.Provider value={enabled ? { runId, transport, retry } : null}>
      {children}
    </RunSummaryStreamContext.Provider>
  );
}
