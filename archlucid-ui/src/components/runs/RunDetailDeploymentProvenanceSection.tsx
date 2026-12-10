"use client";

import type { ReactElement } from "react";
import { useEffect, useState } from "react";

import {
  fetchDeploymentProvenanceSummary,
  type DeploymentProvenanceSummary,
} from "@/lib/fetch-deployment-provenance";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

type RunDetailDeploymentProvenanceSectionProps = {
  readonly runId: string;
};

type LoadState =
  | { readonly kind: "idle" }
  | { readonly kind: "loading" }
  | { readonly kind: "absent" }
  | { readonly kind: "error" }
  | { readonly kind: "ready"; readonly summary: DeploymentProvenanceSummary };

export function RunDetailDeploymentProvenanceSection(
  props: RunDetailDeploymentProvenanceSectionProps,
): ReactElement | null {
  const [state, setState] = useState<LoadState>({ kind: "idle" });

  useEffect(() => {
    let cancelled = false;

    const load = async (): Promise<void> => {
      setState({ kind: "loading" });

      try {
        const summary = await fetchDeploymentProvenanceSummary(props.runId);

        if (cancelled) {
          return;
        }

        if (summary === null) {
          setState({ kind: "absent" });
          return;
        }

        setState({ kind: "ready", summary });
      } catch {
        if (!cancelled) {
          setState({ kind: "error" });
        }
      }
    };

    void load();

    return () => {
      cancelled = true;
    };
  }, [props.runId]);

  if (state.kind === "idle" || state.kind === "loading" || state.kind === "absent") {
    return null;
  }

  if (state.kind === "error") {
    return (
      <div
        className={cn("rounded-md border border-amber-200 bg-amber-50 p-3 dark:border-amber-900 dark:bg-amber-950/40", OPERATOR_TYPOGRAPHY.body)}
        data-testid="run-detail-deployment-provenance-error"
      >
        Deployment provenance could not be loaded for this review.
      </div>
    );
  }

  const totalGaps = state.summary.graphs.reduce((acc, graph) => acc + graph.lineageGapCount, 0);
  const totalDrift = state.summary.graphs.reduce((acc, graph) => acc + graph.fourRealityDriftCount, 0);

  return (
    <div
      className="rounded-md border border-neutral-200 p-3 dark:border-neutral-800"
      data-testid="run-detail-deployment-provenance-section"
    >
      <h3 className={cn("m-0 font-semibold text-neutral-900 dark:text-neutral-100", OPERATOR_TYPOGRAPHY.body)}>
        Deployment provenance (IaC to inventory)
      </h3>
      <p className={cn("m-0 mt-1 text-neutral-700 dark:text-neutral-300", OPERATOR_TYPOGRAPHY.helper)}>
        {state.summary.graphs.length} pinned declaration graph
        {state.summary.graphs.length === 1 ? "" : "s"} with {totalGaps} explicit lineage gap
        {totalGaps === 1 ? "" : "s"}
        {totalDrift > 0
          ? `; ${totalDrift} four-reality drift marker${totalDrift === 1 ? "" : "s"} on the inventory capture.`
          : "."}
        {" "}
        Full JSON is included in the review export ZIP as <code>deployment-provenance.json</code> when present.
      </p>
      <ul className={cn("m-0 mt-2 list-disc pl-5", OPERATOR_TYPOGRAPHY.helper)}>
        {state.summary.graphs.map((graph) => (
          <li key={graph.declarationId} data-testid="run-detail-deployment-provenance-graph-row">
            <span className="font-medium">{graph.declarationId}</span>
            {" "}
            ({graph.sourceFormat}
            ): {graph.nodeCount} nodes, {graph.edgeCount} edges, {graph.inventoryLinkCount} inventory links
          </li>
        ))}
      </ul>
    </div>
  );
}