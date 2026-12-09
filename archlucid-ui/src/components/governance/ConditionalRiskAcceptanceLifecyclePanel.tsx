"use client";

import { useEffect, useState } from "react";

import { fetchConditionalRiskAcceptanceLifecycle } from "@/lib/governance/conditional-risk-acceptance-lifecycle-api";
import type { ConditionalRiskAcceptanceLifecycleView } from "@/lib/governance/conditional-risk-acceptance-lifecycle-types";
import { formatConditionalRiskAcceptanceLifecycleExport } from "@/lib/governance/format-conditional-risk-acceptance-lifecycle";

export type ConditionalRiskAcceptanceLifecyclePanelProps = {
  readonly riskExceptionId: string;
  readonly findingId: string;
};

export function ConditionalRiskAcceptanceLifecyclePanel({
  riskExceptionId,
  findingId,
}: ConditionalRiskAcceptanceLifecyclePanelProps) {
  const [view, setView] = useState<ConditionalRiskAcceptanceLifecycleView | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let cancelled = false;

    void fetchConditionalRiskAcceptanceLifecycle(riskExceptionId, findingId)
      .then((loaded) => {
        if (!cancelled)
          setView(loaded);
      })
      .catch((loadError: unknown) => {
        if (!cancelled)
          setError(loadError instanceof Error ? loadError.message : "Load failed.");
      });

    return () => {
      cancelled = true;
    };
  }, [findingId, riskExceptionId]);

  if (error)
    return <p role="status">{error}</p>;

  if (!view)
    return <p role="status">Loading conditional lifecycle…</p>;

  return (
    <section aria-label="Conditional risk acceptance lifecycle">
      <p>
        Outcome: <strong>{view.outcome ?? "Not evaluated"}</strong>
        {view.findingSuppressed ? " (finding suppressed)" : ""}
      </p>
      <p>Open episodes: {view.episodes.filter((row) => row.closedAtUtc === null).length}</p>
      <details>
        <summary>Export preview (no customer notices)</summary>
        <pre>{formatConditionalRiskAcceptanceLifecycleExport(view)}</pre>
      </details>
    </section>
  );
}