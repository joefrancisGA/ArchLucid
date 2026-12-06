"use client";
import { cn } from "@/lib/utils";
import { OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";

import { useRef, useState } from "react";

import { Button } from "@/components/ui/button";
import { fetchProvenanceNodeExplanationViaProxy } from "@/lib/fetch-provenance-node-explanation";

type Props = {
  runId: string;
  nodeId: string;
};

/** Legacy per-node URL returns 501 Problem+JSON; UI surfaces detail and link to run-level aggregate explanation. */
export function ProvenanceNodeExplainCell(props: Props) {
  // The selected-node aside stays mounted while users switch reviews or nodes.
  return <SelectedNodeExplanation key={`${props.runId}:${props.nodeId}`} {...props} />;
}

function SelectedNodeExplanation({ runId, nodeId }: Props) {
  const [statusLine, setStatusLine] = useState<string>("");
  const [aggregateProxyHref, setAggregateProxyHref] = useState<string | null>(null);

  const inFlight = useRef(false);
  const [busy, setBusy] = useState(false);

  async function explain(): Promise<void> {
    if (inFlight.current) {
      return;
    }

    inFlight.current = true;
    setBusy(true);
    setStatusLine("Requesting explanation…");
    setAggregateProxyHref(null);

    try {
      const result = await fetchProvenanceNodeExplanationViaProxy(runId, nodeId);
      setStatusLine(result.message);
      setAggregateProxyHref(result.aggregateProxyHref);
    } finally {
      inFlight.current = false;
      setBusy(false);
    }
  }

  return (
    <div className="flex flex-col gap-1">
      <Button
        type="button"
        variant="outline"
        size="sm"
        className="h-8 whitespace-nowrap"
        disabled={busy}
        aria-busy={busy}
        onClick={() => void explain()}
      >
        Explain node
      </Button>
      {statusLine ? (
        <p className={cn("m-0 max-w-[280px] text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)} aria-live="polite">
          {statusLine}
        </p>
      ) : null}
      {aggregateProxyHref ? (
        <p className={cn("m-0 max-w-[280px]", OPERATOR_TYPOGRAPHY.helper)}>
          <a
            className={OPERATOR_LINK.nav}
            href={aggregateProxyHref}
            target="_blank"
            rel="noreferrer"
          >
            Open review-level summary
          </a>
        </p>
      ) : null}
    </div>
  );
}
